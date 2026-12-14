using System.Text.RegularExpressions;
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
/// Accounts in different currencies (ECUD3, alternative flow 11; revisado y aprobado por Marcos
/// Escobar): the currency is the one of each account, the user does not choose it. Before the
/// confirmation the controller asks cotizarTransferencia, so the summary says, for example,
/// "¿Transferir 20.00 USD ...? Recibirá 17.25 EUR (tasa 0.8625 al 11/12/2026)"; the confirm step
/// calls registrarTransferencia, and the receipt shows the debited and credited amounts, the rate
/// and its date as the server applied them. A Cliente in JPY cannot type decimals.
/// GET /transferencia?importe=20.00 (and origen for an employee) pre-fills the form ("Transferir este monto").
/// </summary>
[Route("transferencia")]
[AuthFilter]
public partial class TransferenciaController(MovimientoService movimientoService) : ControladorBase
{
    private const string Vista = "transferencia";
    private const string Flash = "comprobanteTransferencia";

    [HttpGet("")]
    public IActionResult Index(string? origen, string? importe)
    {
        Dictionary<string, string>? recibo = TomarFlash(Flash);
        if (recibo is not null)
            return View(Vista, new OperacionVista { Vista = OperacionVista.Comprobante, Recibo = recibo });

        // revisado y aprobado por Marcos Escobar: "Transferir este monto" from the conversion screen
        string? cuentaCliente = CuentaCliente;
        return Formulario(cuentaCliente ?? origen, null, importe, cuentaCliente is not null);
    }

    [HttpPost("")]
    public async Task<IActionResult> Enviar(string? paso, string? origen, string? destino, string? importe, string? clave,
        string? monedaOrigen)
    {
        // A Cliente can only transfer from their own account: the form value is ignored
        string? cuentaCliente = CuentaCliente;
        bool esCliente = cuentaCliente is not null;
        if (esCliente)
            origen = cuentaCliente;

        if (paso == "editar")
            return Formulario(origen, destino, importe, esCliente);

        // Always validated, also on confirm: hidden fields can be tampered with
        MovimientoForm form = MovimientoForm.Transferencia(origen, destino, importe);
        // revisado y aprobado por Marcos Escobar: a Cliente in JPY cannot type decimals; for an
        // employee the server checks it (and the quote answers the message)
        if (form.EsValido && esCliente)
            form.EnMoneda(MonedaSesion);
        if (!form.EsValido)
            return Formulario(origen, destino, importe, esCliente, errores: form.Errores);

        if (paso != "confirmar")
            return await Confirmacion(form, esCliente);

        string claveEnviada = "";
        if (!esCliente)
        {
            // Key of the source account, sent as typed (no trim)
            if (string.IsNullOrWhiteSpace(clave))
                return await Confirmacion(form, esCliente,
                    new Dictionary<string, string> { ["clave"] = RetiroController.ClaveVacia });
            claveEnviada = clave;
        }

        // revisado y aprobado por Marcos Escobar: the server converts by itself when the accounts
        // have different currencies (registrarTransferenciaConversion no longer exists)
        MovimientoResultado resultado = await movimientoService.RegistrarTransferenciaAsync(
            Token, form.Origen, form.Destino, form.Importe!.Value, claveEnviada);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        if (!resultado.Ok)
            return Formulario(origen, destino, importe, esCliente, error: resultado.Mensaje);

        // revisado y aprobado por Marcos Escobar: debited amount in the source currency and, with
        // conversion, the credited amount, the rate and its date the server really applied
        string moneda = resultado.Conversion && resultado.MonedaOrigen.Length > 0
            ? resultado.MonedaOrigen
            : MonedaValida(monedaOrigen) ?? form.Moneda;
        string debitado = Formatos.Dinero(form.Importe, moneda);
        // Never the key
        Dictionary<string, string> recibo = Recibo("Transferencia", resultado, debitado, moneda);
        recibo["origen"] = form.Origen;
        recibo["destino"] = form.Destino;
        if (resultado.Conversion)
        {
            recibo.Remove("importe");
            recibo["debitado"] = debitado;
            recibo["acreditado"] = resultado.Acreditado;
            recibo["tasa"] = resultado.Tasa;
        }
        GuardarFlash(Flash, recibo);

        // Post/Redirect/Get: a browser refresh never repeats the transfer
        return Redirect("~/transferencia");
    }

    // Form state keeping what the user typed
    // revisado y aprobado por Marcos Escobar: the amount label shows the currency of the session
    private ViewResult Formulario(string? origen, string? destino, string? importe, bool esCliente,
        IReadOnlyDictionary<string, string>? errores = null, string? error = null)
        => View(Vista, new OperacionVista
        {
            Origen = origen,
            Destino = destino,
            Importe = importe,
            EsCliente = esCliente,
            Errores = errores ?? new Dictionary<string, string>(),
            Error = error,
            MonedaCuenta = MonedaSesion,
        });

    // Confirmation state with the validated values (the key input is always rendered empty).
    // revisado y aprobado por Marcos Escobar: it first asks the server for the quote (validates
    // the data and, between currencies, the amount the destination receives); on error the form
    // keeps the data and shows the message (alternative flow 12)
    private async Task<IActionResult> Confirmacion(MovimientoForm form, bool esCliente,
        IReadOnlyDictionary<string, string>? errores = null)
    {
        Cotizacion cotizacion = await movimientoService.CotizarTransferenciaAsync(
            Token, form.Origen, form.Destino, form.Importe!.Value);
        if (cotizacion.SesionExpirada)
            return SesionExpirada();
        if (!cotizacion.Ok)
            return Formulario(form.Origen, form.Destino, form.ImporteTexto, esCliente, error: cotizacion.Mensaje);
        return View(Vista, new OperacionVista
        {
            Vista = OperacionVista.Confirmacion,
            Origen = form.Origen,
            Destino = form.Destino,
            Importe = form.ImporteTexto,
            ImporteFormateado = Formatos.Dinero(form.Importe, cotizacion.MonedaOrigen),
            EsCliente = esCliente,
            Errores = errores ?? new Dictionary<string, string>(),
            Cotizacion = cotizacion,
            MonedaOrigen = cotizacion.MonedaOrigen,
        });
    }

    // revisado y aprobado por Marcos Escobar
    // Currency the quote put in the confirmation: only a well-formed code, else null
    private static string? MonedaValida(string? valor)
    {
        string codigo = Formatos.Codigo(valor);
        return PatronMoneda().IsMatch(codigo) ? codigo : null;
    }

    [GeneratedRegex(@"\A[A-Z]{3}\z")]
    private static partial Regex PatronMoneda();
}
