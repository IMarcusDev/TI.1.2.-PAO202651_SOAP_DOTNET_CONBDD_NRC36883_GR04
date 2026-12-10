using System.Globalization;
using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

/// <summary>
/// Pagos QR (Parte Práctica Dos).
/// Empleado: crea el cobro de un establecimiento y muestra el QR (GET /pagosqr/cobro/{token}).
/// Cliente: pega el enlace o escanea el QR, ve el comercio y el importe, confirma con la clave de su
/// cuenta y recibe el comprobante. El historial muestra los pagos de su cuenta.
/// </summary>
[Route("pagosqr")]
[AuthFilter]
public class PagosQRController(PagoQRService pagoQRService) : ControladorBase
{
    public const string SoloEmpleados = "Esta pantalla es solo para empleados.";
    public const string SoloClientes = "Solo un cliente puede pagar un código QR.";
    public const string ImporteInvalido = "El importe debe ser mayor que cero y tener como máximo dos decimales.";
    public const string EnlaceInvalido = "El enlace o código no es válido.";
    public const string ClaveVacia = "Ingrese la clave de la cuenta.";
    public const string ElijaEstablecimiento = "Elija un establecimiento.";

    private const string VistaInicio = "pagosQR";
    private const string VistaCobro = "pagosQRCobro";
    private const string VistaResolver = "pagosQRResolver";
    private const string VistaComprobante = "pagosQRComprobante";
    private const string FlashComprobante = "comprobantePagoQR";
    private const string FlashError = "errorPagoQR";
    private const string SegmentoRuta = "/PagosQR/Resolver/";

    private bool EsEmpleado => SesionUsuario.EsEmpleado(HttpContext.Session);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? cuenta)
    {
        string? errorPrevio = TomarFlash(FlashError)?.GetValueOrDefault("error");

        if (EsEmpleado)
        {
            PagoQRResultado<List<EstablecimientoQR>> establecimientos = await pagoQRService.ConsultarEstablecimientosAsync(Token);
            if (establecimientos.SesionExpirada)
                return SesionExpirada();

            // S25: el Empleado consulta el historial de cualquier cuenta; la regla de acceso la aplica el servidor
            string cuentaBuscada = cuenta?.Trim() ?? "";
            PagoQRResultado<List<PagoQRHistorial>>? historial = null;
            if (cuentaBuscada.Length > 0)
            {
                historial = await pagoQRService.ConsultarPagosAsync(Token, cuentaBuscada);
                if (historial.SesionExpirada)
                    return SesionExpirada();
            }
            return View(VistaInicio, new PagosQRVistaInicio
            {
                EsEmpleado = true,
                Establecimientos = establecimientos.Datos ?? [],
                Error = errorPrevio ?? (establecimientos.Ok ? null : establecimientos.Mensaje),
                CuentaConsultada = cuentaBuscada,
                Pagos = historial?.Datos ?? [],
                ErrorHistorial = historial is { Ok: false } ? historial.Mensaje : null,
            });
        }

        PagoQRResultado<List<PagoQRHistorial>> pagos = await pagoQRService.ConsultarPagosAsync(Token, CuentaCliente ?? "");
        if (pagos.SesionExpirada)
            return SesionExpirada();
        return View(VistaInicio, new PagosQRVistaInicio
        {
            EsEmpleado = false,
            Pagos = pagos.Datos ?? [],
            Error = errorPrevio ?? (pagos.Ok ? null : pagos.Mensaje),
        });
    }

    // Empleado: crea la solicitud y muestra el QR (Post/Redirect/Get: un refresh no crea otra)
    [HttpPost("crear")]
    public async Task<IActionResult> Crear(int? idEstablecimiento, string? importe)
    {
        if (!EsEmpleado)
            return View(VistaInicio, new PagosQRVistaInicio { SoloEmpleados = true, Error = SoloEmpleados });

        if (!decimal.TryParse(importe, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal monto)
            || monto <= 0
            || decimal.Round(monto, 2) != monto)
            return await IndexConError(ImporteInvalido, idEstablecimiento, importe);
        if (idEstablecimiento is null or <= 0)
            return await IndexConError(ElijaEstablecimiento, idEstablecimiento, importe);

        PagoQRResultado<SolicitudQR> solicitud = await pagoQRService.CrearSolicitudAsync(Token, idEstablecimiento.Value, monto);
        if (solicitud.SesionExpirada)
            return SesionExpirada();
        if (!solicitud.Ok)
            return await IndexConError(solicitud.Mensaje, idEstablecimiento, importe);

        return Redirect("~/pagosqr/cobro/" + Uri.EscapeDataString(solicitud.Datos!.Token));
    }

    [HttpGet("cobro/{token}")]
    public async Task<IActionResult> Cobro(string token)
    {
        if (!EsEmpleado)
            return View(VistaInicio, new PagosQRVistaInicio { SoloEmpleados = true, Error = SoloEmpleados });

        PagoQRResultado<SolicitudQR> solicitud = await pagoQRService.ConsultarSolicitudAsync(Token, token);
        if (solicitud.SesionExpirada)
            return SesionExpirada();
        if (!solicitud.Ok || solicitud.Datos is null)
            return Volver(solicitud.Mensaje);

        string enlace = Enlace(solicitud.Datos.Token);
        return View(VistaCobro, new PagosQRVistaCobro
        {
            Token = solicitud.Datos.Token,
            Enlace = enlace,
            QrDataUri = GeneradorQr.SvgDataUri(enlace),
            Comercio = solicitud.Datos.Comercio,
            Importe = solicitud.Datos.Importe,
            FechaExpiracion = solicitud.Datos.FechaExpiracion,
            Vigente = solicitud.Datos.Vigente,
        });
    }

    // Cliente: pega el enlace o el código que leyó la cámara
    [HttpPost("buscar")]
    public IActionResult Buscar(string? enlace)
    {
        string? token = ExtraerToken(enlace);
        if (token is null)
            return Volver(EnlaceInvalido);

        return Redirect("~/pagosqr/resolver/" + Uri.EscapeDataString(token));
    }

    [HttpGet("resolver/{token}")]
    public async Task<IActionResult> Resolver(string token)
    {
        if (EsEmpleado)
            return View(VistaInicio, new PagosQRVistaInicio { SoloEmpleados = true, Error = SoloClientes });

        return await MostrarResolver(token, TomarFlash(FlashError)?.GetValueOrDefault("error"));
    }

    // RQ04/RQ05: el cliente paga solo desde su cuenta; la clave nunca vuelve a la página
    [HttpPost("pagar")]
    public async Task<IActionResult> Pagar(string? token, string? clave)
    {
        if (EsEmpleado)
            return View(VistaInicio, new PagosQRVistaInicio { SoloEmpleados = true, Error = SoloClientes });

        string? tokenLimpio = ExtraerToken(token);
        if (tokenLimpio is null)
            return Volver(EnlaceInvalido);
        if (string.IsNullOrEmpty(clave))
            return await MostrarResolver(tokenLimpio, ClaveVacia);

        PagoQRResultado<ComprobanteQR> pago = await pagoQRService.PagarAsync(Token, tokenLimpio, CuentaCliente ?? "", clave);
        if (pago.SesionExpirada)
            return SesionExpirada();
        if (!pago.Ok)
            return await MostrarResolver(tokenLimpio, pago.Mensaje);

        ComprobanteQR c = pago.Datos!;
        GuardarFlash(FlashComprobante, new Dictionary<string, string>
        {
            ["idPago"] = c.IdPago.ToString(CultureInfo.InvariantCulture),
            ["referencia"] = c.Referencia,
            ["comercio"] = c.Comercio,
            ["importe"] = c.Importe.ToString("0.00", CultureInfo.InvariantCulture),
            ["cuenta"] = c.CuentaOrigen,
            ["fecha"] = c.FechaPago.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
            ["saldo"] = c.NuevoSaldo.ToString("0.00", CultureInfo.InvariantCulture),
        });
        return Redirect("~/pagosqr/comprobante");
    }

    [HttpGet("comprobante")]
    public IActionResult Comprobante()
    {
        Dictionary<string, string>? recibo = TomarFlash(FlashComprobante);
        if (recibo is null)
            return Redirect("~/pagosqr");

        return View(VistaComprobante, new PagosQRVistaComprobante { Recibo = recibo });
    }

    private async Task<IActionResult> MostrarResolver(string token, string? error)
    {
        PagoQRResultado<SolicitudQR> solicitud = await pagoQRService.ConsultarSolicitudAsync(Token, token);
        if (solicitud.SesionExpirada)
            return SesionExpirada();
        if (!solicitud.Ok || solicitud.Datos is null)
            return Volver(solicitud.Mensaje);

        SolicitudQR datos = solicitud.Datos;
        return View(VistaResolver, new PagosQRVistaResolver
        {
            Token = datos.Token,
            Comercio = datos.Comercio,
            Importe = datos.Importe,
            FechaExpiracion = datos.FechaExpiracion,
            EstadoSolicitud = datos.Estado,
            PuedePagar = datos.Vigente && !string.IsNullOrEmpty(CuentaCliente),
            CuentaOrigen = CuentaCliente ?? "",
            Error = error,
        });
    }

    private async Task<IActionResult> IndexConError(string error, int? idEstablecimiento, string? importe)
    {
        PagoQRResultado<List<EstablecimientoQR>> establecimientos = await pagoQRService.ConsultarEstablecimientosAsync(Token);
        if (establecimientos.SesionExpirada)
            return SesionExpirada();
        return View(VistaInicio, new PagosQRVistaInicio
        {
            EsEmpleado = true,
            Establecimientos = establecimientos.Datos ?? [],
            Error = error,
            EstablecimientoElegido = idEstablecimiento,
            ImporteIngresado = importe,
        });
    }

    // Vuelve al inicio con un mensaje en el flash (no en la URL)
    private IActionResult Volver(string mensaje)
    {
        GuardarFlash(FlashError, new Dictionary<string, string> { ["error"] = mensaje });
        return Redirect("~/pagosqr");
    }

    // El enlace del QR: <base>/PagosQR/Resolver/<token>
    private string Enlace(string token) => $"{Request.Scheme}://{Request.Host}{SegmentoRuta}{token}";

    /// <summary>Token from a pasted link or a bare token. Null when it does not look like one.</summary>
    public static string? ExtraerToken(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;

        string limpio = texto.Trim();
        int indice = limpio.IndexOf(SegmentoRuta, StringComparison.OrdinalIgnoreCase);
        string candidato = indice >= 0 ? limpio[(indice + SegmentoRuta.Length)..] : limpio;
        int fin = candidato.IndexOfAny(['?', '#', '/']);
        if (fin >= 0)
            candidato = candidato[..fin];

        // Token de 32 bytes en base64url: 43 caracteres
        bool valido = candidato.Length is >= 20 and <= 64
            && candidato.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_');
        return valido ? candidato : null;
    }
}
