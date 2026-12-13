using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

/// <summary>
/// Controller of the transfer screen.
/// GET  /transferencia                 -> empty form, or the receipt after a successful transfer
/// POST /transferencia paso=revisar    -> validates and shows the confirmation
/// POST /transferencia paso=editar     -> back to the form keeping the values
/// POST /transferencia paso=confirmar  -> re-validates, calls the SOAP service and redirects (PRG)
/// Empleado: any source account; its key is asked on the confirmation step.
/// Cliente: the source is always the account stored in session at login, no key (sent as "").
/// The key is only read on confirm: it is never put in the view or the session.
/// Optional "Moneda de recepción" (ECUD3, alternative flow 11; revisado y aprobado por Marcos
/// Escobar): the confirmation shows the approximate equivalent (convertirMonto) and the confirm
/// step calls registrarTransferenciaConversion; the receipt shows the equivalent, rate and date.
/// GET /transferencia?importe=20.00&amp;moneda=EUR pre-fills the form ("Transferir este monto").
/// </summary>
[Route("transferencia")]
[AuthFilter]
public class TransferenciaController(MovimientoService movimientoService, ConversionService conversionService)
    : ControladorBase
{
    private const string Vista = "transferencia";
    private const string Flash = "comprobanteTransferencia";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? origen, string? importe, string? moneda)
    {
        Dictionary<string, string>? recibo = TomarFlash(Flash);
        if (recibo is not null)
            return View(Vista, new OperacionVista { Vista = OperacionVista.Comprobante, Recibo = recibo });

        // revisado y aprobado por Marcos Escobar: "Transferir este monto" from the conversion screen
        string? cuentaCliente = CuentaCliente;
        return await Formulario(cuentaCliente ?? origen, null, importe, cuentaCliente is not null, MonedaDe(moneda));
    }

    [HttpPost("")]
    public async Task<IActionResult> Enviar(string? paso, string? origen, string? destino, string? importe, string? clave,
        string? moneda)
    {
        string monedaRecepcion = MonedaDe(moneda);

        // A Cliente can only transfer from their own account: the form value is ignored
        string? cuentaCliente = CuentaCliente;
        bool esCliente = cuentaCliente is not null;
        if (esCliente)
            origen = cuentaCliente;

        if (paso == "editar")
            return await Formulario(origen, destino, importe, esCliente, monedaRecepcion);

        // Always validated, also on confirm: hidden fields can be tampered with
        MovimientoForm form = MovimientoForm.Transferencia(origen, destino, importe);
        if (!form.EsValido)
            return await Formulario(origen, destino, importe, esCliente, monedaRecepcion, errores: form.Errores);

        if (paso != "confirmar")
            return await Confirmacion(form, esCliente, monedaRecepcion);

        string claveEnviada = "";
        if (!esCliente)
        {
            // Key of the source account, sent as typed (no trim)
            if (string.IsNullOrWhiteSpace(clave))
                return await Confirmacion(form, esCliente, monedaRecepcion,
                    new Dictionary<string, string> { ["clave"] = RetiroController.ClaveVacia });
            claveEnviada = clave;
        }

        // revisado y aprobado por Marcos Escobar: with a receiving currency the server converts too
        MovimientoResultado resultado = monedaRecepcion.Length == 0
            ? await movimientoService.RegistrarTransferenciaAsync(
                Token, form.Origen, form.Destino, form.Importe!.Value, claveEnviada)
            : await movimientoService.RegistrarTransferenciaConversionAsync(
                Token, form.Origen, form.Destino, form.Importe!.Value, claveEnviada, monedaRecepcion);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        if (!resultado.Ok)
            return await Formulario(origen, destino, importe, esCliente, monedaRecepcion, error: resultado.Mensaje);

        // Never the key
        Dictionary<string, string> recibo = Recibo("Transferencia", resultado, form.ImporteFormateado);
        recibo["origen"] = form.Origen;
        recibo["destino"] = form.Destino;
        // revisado y aprobado por Marcos Escobar: "Enviado: 20.00 USD. Equivalente: 18.48 EUR (...)"
        if (resultado.Equivalente.Length > 0)
        {
            recibo["enviado"] = Formatos.Monto(form.Importe) + " USD";
            recibo["equivalente"] = resultado.Equivalente;
        }
        GuardarFlash(Flash, recibo);

        // Post/Redirect/Get: a browser refresh never repeats the transfer
        return Redirect("~/transferencia");
    }

    // Form state keeping what the user typed; the currencies come from the server
    // (revisado y aprobado por Marcos Escobar: without them the selector only offers USD)
    private async Task<ViewResult> Formulario(string? origen, string? destino, string? importe, bool esCliente,
        string moneda, IReadOnlyDictionary<string, string>? errores = null, string? error = null)
        => View(Vista, new OperacionVista
        {
            Origen = origen,
            Destino = destino,
            Importe = importe,
            EsCliente = esCliente,
            Errores = errores ?? new Dictionary<string, string>(),
            Error = error,
            Monedas = (await conversionService.ListarMonedasAsync()).Monedas,
            Moneda = moneda,
        });

    // Confirmation state with the validated values (the key input is always rendered empty).
    // revisado y aprobado por Marcos Escobar: with a receiving currency it first asks the server
    // for the approximate equivalent; if it cannot be calculated the form shows the message
    private async Task<IActionResult> Confirmacion(MovimientoForm form, bool esCliente, string moneda,
        IReadOnlyDictionary<string, string>? errores = null)
    {
        Conversion? conversion = null;
        if (moneda.Length > 0)
        {
            ResultadoConversion resultado = await conversionService.ConvertirMontoAsync(
                Token, form.Origen, form.Importe!.Value, moneda);
            if (resultado.SesionExpirada)
                return SesionExpirada();
            if (!resultado.Ok)
                return await Formulario(form.Origen, form.Destino, form.ImporteTexto, esCliente, moneda, error: resultado.Mensaje);
            conversion = resultado.Conversion;
        }
        return View(Vista, new OperacionVista
        {
            Vista = OperacionVista.Confirmacion,
            Origen = form.Origen,
            Destino = form.Destino,
            Importe = form.ImporteTexto,
            ImporteFormateado = form.ImporteFormateado,
            EsCliente = esCliente,
            Errores = errores ?? new Dictionary<string, string>(),
            Moneda = moneda,
            Conversion = conversion,
        });
    }

    // revisado y aprobado por Marcos Escobar
    // Receiving currency: "" (or USD) means a plain transfer in dollars
    private static string MonedaDe(string? valor)
    {
        string moneda = valor?.Trim().ToUpperInvariant() ?? "";
        return moneda == "USD" ? "" : moneda;
    }
}
