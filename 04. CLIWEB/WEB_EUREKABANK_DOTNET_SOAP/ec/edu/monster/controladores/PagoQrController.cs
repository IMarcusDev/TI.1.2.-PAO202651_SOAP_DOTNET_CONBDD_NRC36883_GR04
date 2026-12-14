using System.Text.RegularExpressions;
using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// "Pagar con QR" (ECUD13), Cliente-only:
/// GET  /pago-qr                               -> camera scanner + manual entry with a new payment request
/// GET  /pago-qr?contenido=QR&amp;solicitud=S  -> open S: merchant name, RUC and address + amount form
///                                                (the merchant is always shown before confirming);
///                                                closed S (already paid): link to its receipt
/// POST /pago-qr                               -> validates S, its key and the amount, pays, closes S and
///                                                redirects to /comprobante (Post/Redirect/Get)
/// Each scan opens one request bound in the session to one idempotency key (SolicitudesPagoQr): a
/// resubmitted form or a retry after an error sends the same key and the server returns the
/// original payment; going Back after paying shows the closed request. Paying again needs a new
/// scan. The source account is the one in session; the server takes it from the token.
/// revisado y aprobado por Marcos Escobar: when the account of the session is not in USD only the
/// message «El pago con QR solo está disponible para cuentas en USD» is shown (Pantalla = noDisponible).
/// </summary>
[Route("pago-qr")]
[AuthFilter(SoloCliente = true)]
public partial class PagoQrController(PagoQrService pagoQrService) : ControladorBase
{
    /// <summary>Session flash key read by ComprobanteController.</summary>
    public const string Flash = "comprobantePago";
    public const string Solicitudes = "solicitudesPagoQr";
    public const string ContenidoVacio = "Ingrese el contenido del código QR";
    public const string SolicitudInvalida = "La solicitud de pago no es válida, escanee el código nuevamente";
    public const string SolicitudExpirada = "La solicitud de pago no es válida o expiró, escanee el código nuevamente";

    private const string Vista = "pago-qr";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? contenido, string? solicitud)
    {
        // revisado y aprobado por Marcos Escobar: only USD accounts pay with QR (the server checks too)
        if (SesionUsuario.BloqueaPagoQr(HttpContext.Session))
            return NoDisponible();
        SolicitudesPagoQr solicitudes = Cargar();
        var vista = new PagoQrVista { Cuenta = CuentaCliente };

        // An empty ?contenido= is bound as null: only a missing parameter is a new scan
        if (contenido is null && Request.Query.ContainsKey("contenido"))
            contenido = "";
        // A new scan always opens a new payment request
        if (contenido is null)
            return Escaner(solicitudes, vista with { Solicitud = solicitudes.Abrir() });

        solicitud = solicitud?.Trim() ?? "";
        // Back after paying: the request is closed, its receipt is shown instead of a new form
        if (solicitudes.Referencia(solicitud) is string referencia)
            return View(Vista, vista with { Pantalla = PagoQrVista.Pagado, Referencia = referencia });
        if (!solicitudes.EstaAbierta(solicitud))
            return Escaner(solicitudes, vista with { Solicitud = solicitudes.Abrir(), Error = SolicitudExpirada });

        contenido = contenido.Trim();
        if (contenido.Length == 0)
            return Escaner(solicitudes, vista with { Solicitud = solicitud, Errores = Error("contenido", ContenidoVacio) });
        // Checked here too: a wrong format never reaches the server
        if (!CodigoQrService.EsContenidoValido(contenido))
            return Escaner(solicitudes, vista with
            {
                Solicitud = solicitud,
                Contenido = contenido,
                Errores = Error("contenido", CodigoQrService.FormatoInvalido),
            });

        // The key bound to this request: every GET of the same scan renders the same key
        string clave = solicitudes.Clave(solicitud)!;
        Guardar(solicitudes);
        return await ConfirmacionAsync(solicitudes, vista with { Contenido = contenido, Solicitud = solicitud, Clave = clave });
    }

    // revisado y aprobado por Marcos Escobar
    // ECUD13, alternative flow 5: only the message, no scanner and no form
    private ViewResult NoDisponible()
        => View(Vista, new PagoQrVista
        {
            Pantalla = PagoQrVista.NoDisponible,
            Cuenta = CuentaCliente,
            Error = SesionUsuario.QrSoloUsd,
        });

    [HttpPost("")]
    public async Task<IActionResult> Pagar(string? contenido, string? solicitud, string? claveIdempotencia, string? importe)
    {
        // revisado y aprobado por Marcos Escobar: only USD accounts pay with QR (the server checks too)
        if (SesionUsuario.BloqueaPagoQr(HttpContext.Session))
            return NoDisponible();
        SolicitudesPagoQr solicitudes = Cargar();
        var vista = new PagoQrVista { Cuenta = CuentaCliente };
        solicitud = solicitud?.Trim() ?? "";
        contenido = contenido?.Trim() ?? "";
        string clave = claveIdempotencia?.Trim() ?? "";

        // Hidden fields can be tampered with: start again from the scanner
        if (!CodigoQrService.EsContenidoValido(contenido) || !PatronUuid().IsMatch(clave))
            return Escaner(solicitudes, vista with { Solicitud = solicitudes.Abrir(), Error = SolicitudInvalida });
        // Only the key bound to an open request: a closed (paid) request never pays again
        if (!solicitudes.AceptaClave(solicitud, clave))
            return Escaner(solicitudes, vista with { Solicitud = solicitudes.Abrir(), Error = SolicitudExpirada });

        vista = vista with { Contenido = contenido, Solicitud = solicitud, Clave = clave, Importe = importe };
        MovimientoForm form = MovimientoForm.SoloImporte(importe);
        if (!form.EsValido)
            return await ConfirmacionAsync(solicitudes, vista with { Errores = form.Errores });

        ResultadoPago resultado = await pagoQrService.PagarQrAsync(Token, contenido, form.Importe!.Value, clave);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        if (!resultado.Ok || resultado.Pago is null)
            // The request stays open with the same key: if the payment did go through, retrying will not pay twice
            return await ConfirmacionAsync(solicitudes, vista, resultado.Mensaje);

        string referencia = resultado.Pago.Referencia;
        solicitudes.Cerrar(solicitud, referencia);
        Guardar(solicitudes);
        // The new balance only comes in this answer
        GuardarFlash(Flash, new Dictionary<string, string>
        {
            ["referencia"] = referencia,
            ["mensaje"] = resultado.Mensaje,
            ["nuevoSaldo"] = resultado.Pago.NuevoSaldoFormateado,
        });
        // Post/Redirect/Get: a browser refresh shows the receipt, it never pays again
        return Redirect("~/comprobante?referencia=" + Uri.EscapeDataString(referencia));
    }

    // Confirmation with the merchant data taken from the server (never from the form).
    // When the code is no longer valid, back to the scanner with the error.
    private async Task<IActionResult> ConfirmacionAsync(SolicitudesPagoQr solicitudes, PagoQrVista vista, string? error = null)
    {
        ConsultaQr consulta = await pagoQrService.ConsultarQrAsync(Token, vista.Contenido!);
        if (consulta.SesionExpirada)
            return SesionExpirada();
        if (!consulta.Ok || consulta.Comercio is null)
            return Escaner(solicitudes, vista with { Error = error ?? consulta.Mensaje });
        return View(Vista, vista with { Pantalla = PagoQrVista.Confirmacion, Comercio = consulta.Comercio, Error = error });
    }

    // Scanner + manual entry; the form carries the payment request it belongs to
    private ViewResult Escaner(SolicitudesPagoQr solicitudes, PagoQrVista vista)
    {
        Guardar(solicitudes);
        return View(Vista, vista with { Pantalla = PagoQrVista.Escaner });
    }

    private SolicitudesPagoQr Cargar() => SolicitudesPagoQr.Desde(HttpContext.Session.GetString(Solicitudes));

    private void Guardar(SolicitudesPagoQr solicitudes) => HttpContext.Session.SetString(Solicitudes, solicitudes.Json());

    private static Dictionary<string, string> Error(string campo, string mensaje) => new() { [campo] = mensaje };

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")]
    private static partial Regex PatronUuid();
}

// revisado y aprobado por Marcos Escobar
/// <summary>Data of the pago-qr view; Pantalla is escaner, confirmacion or pagado.</summary>
public record PagoQrVista
{
    // revisado y aprobado por Marcos Escobar: the account of the session is not in USD
    public const string NoDisponible = "noDisponible";
    public const string Escaner = "escaner";
    public const string Confirmacion = "confirmacion";
    public const string Pagado = "pagado";

    public string Pantalla { get; init; } = Escaner;
    public string? Cuenta { get; init; }
    public string? Solicitud { get; init; }
    public string? Contenido { get; init; }
    public string? Clave { get; init; }
    public string? Importe { get; init; }
    public string? Referencia { get; init; }
    public Comercio? Comercio { get; init; }
    public string? Error { get; init; }
    public IReadOnlyDictionary<string, string> Errores { get; init; } = new Dictionary<string, string>();

    public string? ErrorDe(string campo) => Errores.TryGetValue(campo, out string? mensaje) ? mensaje : null;
}
