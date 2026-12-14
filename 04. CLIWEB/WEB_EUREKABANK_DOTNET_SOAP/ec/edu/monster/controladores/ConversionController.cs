using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Controller of the "Conversión de moneda" screen (ECUD10): the equivalent of an amount the user
/// chooses, calculated by the server (convertirMonto). Informative, so it only answers GET.
/// GET /conversion                                   -> form with the currencies of the server
/// GET /conversion?cuenta=X&amp;importe=20&amp;moneda=EUR -> equivalent, rate, its date and the balance left
/// Cliente: always the account stored in session at login (shown with its balance); the parameter
/// is ignored. The result offers "Transferir este monto", which opens the transfer with the amount.
/// revisado y aprobado por Marcos Escobar: the amount is in the currency of the account ("Monto
/// (EUR)"); for a Cliente the target list leaves that currency out and a JPY amount cannot have
/// decimals. For an employee the account changes in every query: the server checks both rules.
/// </summary>
[Route("conversion")]
[AuthFilter]
public class ConversionController(ConversionService conversionService, MovimientoService movimientoService)
    : ControladorBase
{
    public const string CuentaVacia = "Ingrese el número de cuenta";
    public const string MonedaVacia = "Seleccione la moneda de destino";

    private const string Vista = "conversion";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? cuenta, string? importe, string? moneda)
    {
        // Step 2: the currencies come from the server (listarMonedas)
        ListaMonedas monedas = await conversionService.ListarMonedasAsync();
        string? error = monedas.Ok ? null : monedas.Mensaje;

        // A Cliente converts from their own account, shown with its balance
        string? cuentaCliente = CuentaCliente;
        string? saldo = null;
        // revisado y aprobado por Marcos Escobar: currency of the Cliente account (query or session)
        string? monedaCuenta = cuentaCliente is null ? null : MonedaSesion;
        if (cuentaCliente is not null)
        {
            HistorialCuenta datos = await movimientoService.ConsultarMovimientosAsync(Token, cuentaCliente);
            if (datos.SesionExpirada)
                return SesionExpirada();
            saldo = datos.Cuenta?.SaldoFormateado;
            if (Formatos.Codigo(datos.Cuenta?.Moneda) is { Length: > 0 } codigo)
                monedaCuenta = codigo;
        }

        var vista = new ConversionVista
        {
            // revisado y aprobado por Marcos Escobar: the target list leaves the account currency out
            Monedas = monedaCuenta is null ? monedas.Monedas : monedas.Monedas.Where(m => m.Codigo != monedaCuenta).ToList(),
            MonedaCuenta = monedaCuenta,
            EsCliente = cuentaCliente is not null,
            Cuenta = cuentaCliente ?? cuenta?.Trim(),
            SaldoCliente = saldo,
            Importe = importe,
            Moneda = moneda?.Trim(),
            Error = error,
        };

        // The form was not submitted yet: only show it
        if (importe is null)
            return View(Vista, vista);

        // Step 4: format checks before calling the server
        var errores = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(vista.Cuenta))
            errores["cuenta"] = CuentaVacia;
        MovimientoForm form = MovimientoForm.SoloImporte(importe);
        // revisado y aprobado por Marcos Escobar: none in JPY (ECUD10 step 4)
        if (form.EsValido && monedaCuenta is not null)
            form.EnMoneda(monedaCuenta);
        foreach ((string campo, string mensaje) in form.Errores)
            errores[campo] = mensaje;
        if (string.IsNullOrEmpty(vista.Moneda))
            errores["moneda"] = MonedaVacia;
        if (errores.Count > 0)
            return View(Vista, vista with { Errores = errores });

        // Steps 5-8 run on the server; on error the form keeps its data (alternative flow 3)
        ResultadoConversion resultado = await conversionService.ConvertirMontoAsync(
            Token, vista.Cuenta!, form.Importe!.Value, vista.Moneda!);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        return View(Vista, resultado.Ok
            ? vista with { Conversion = resultado.Conversion }
            : vista with { Error = resultado.Mensaje });
    }
}

// revisado y aprobado por Marcos Escobar
/// <summary>Data of the conversion view.</summary>
public record ConversionVista
{
    public IReadOnlyList<Moneda> Monedas { get; init; } = [];
    public bool EsCliente { get; init; }
    public string? Cuenta { get; init; }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Currency of the Cliente account (the amount is in it), or null for an employee.</summary>
    public string? MonedaCuenta { get; init; }

    /// <summary>Balance of the Cliente's account, e.g. 500.00 USD (null if it could not be read).</summary>
    public string? SaldoCliente { get; init; }

    public string? Importe { get; init; }
    public string? Moneda { get; init; }
    public IReadOnlyDictionary<string, string> Errores { get; init; } = new Dictionary<string, string>();
    public string? Error { get; init; }
    public Conversion? Conversion { get; init; }

    public string? ErrorDe(string campo) => Errores.TryGetValue(campo, out string? mensaje) ? mensaje : null;
}
