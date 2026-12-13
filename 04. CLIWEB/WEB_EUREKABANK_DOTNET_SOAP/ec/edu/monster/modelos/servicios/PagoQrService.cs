using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Client-side access to the SOAP PagoQrWebService (ECUD12-15). Every operation needs the session
/// token; the server decides what each role may do (Empleado: merchants and reversals, Cliente:
/// payments from their own account). Every failure comes back as Ok = false with a message to
/// show; a rejected token also sets SesionExpirada.
/// </summary>
public class PagoQrService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioPagoQr, RutasSoap.ContratoPagoQr)
{
    /// <summary>A payment or a reversal may have been committed on the server.</summary>
    public const string SinRespuestaATiempo = "El servidor no respondió a tiempo. "
        + "La operación pudo haberse registrado: verifique el historial de pagos antes de volver a intentarlo";

    public const string NoSePudoRegistrarEstablecimiento = "No se pudo registrar el establecimiento";
    public const string NoSePudieronListarEstablecimientos = "No se pudieron consultar los establecimientos";
    public const string NoSePudoConsultarQr = "No se pudo consultar el código QR";
    public const string NoSePudoRegistrarPago = "No se pudo registrar el pago";
    public const string NoSePudoConsultarPago = "No se pudo consultar el pago";
    public const string NoSePudoConsultarHistorial = "No se pudo consultar el historial de pagos";
    public const string NoSePudoAnular = "No se pudo anular el pago";

    /// <summary>Registers a merchant and its QR code (Empleado). Empty optional fields are not sent.</summary>
    public async Task<RegistroEstablecimiento> RegistrarEstablecimientoAsync(string token, string nombre, string ruc,
        string direccion, string? telefono, string? correo, string cuentaReceptora)
    {
        (SoapLectorRespuesta? r, string? error, bool expirada) = await LlamarAsync(Peticion("registrarEstablecimiento")
            .Parametro("token", token)
            .Parametro("nombre", nombre)
            .Parametro("ruc", ruc)
            .Parametro("direccion", direccion)
            .Parametro("telefono", Opcional(telefono))
            .Parametro("correo", Opcional(correo))
            .Parametro("cuentaReceptora", cuentaReceptora), NoSePudoRegistrarEstablecimiento);
        if (r is null)
            return RegistroEstablecimiento.Error(error!, expirada);
        IReadOnlyDictionary<string, string>? e = r.Registros("contenidoQr").FirstOrDefault();
        return e is null
            ? RegistroEstablecimiento.Error(NoSePudoRegistrarEstablecimiento)
            : new RegistroEstablecimiento(true, Mensaje(r, NoSePudoRegistrarEstablecimiento), Establecimiento(e));
    }

    /// <summary>Registered merchants with their QR content (Empleado).</summary>
    public async Task<ListaEstablecimientos> ListarEstablecimientosAsync(string token)
    {
        (SoapLectorRespuesta? r, string? error, bool expirada) = await LlamarAsync(
            Peticion("listarEstablecimientos").Parametro("token", token), NoSePudieronListarEstablecimientos);
        return r is null
            ? ListaEstablecimientos.Error(error!, expirada)
            : new ListaEstablecimientos(true, r.Texto("mensaje") ?? "", r.Registros("contenidoQr").Select(Establecimiento).ToList());
    }

    /// <summary>Public data of the merchant behind a QR content (any session).</summary>
    public async Task<ConsultaQr> ConsultarQrAsync(string token, string contenidoQr)
    {
        (SoapLectorRespuesta? r, string? error, bool expirada) = await LlamarAsync(Peticion("consultarQr")
            .Parametro("token", token)
            .Parametro("contenidoQr", contenidoQr), NoSePudoConsultarQr);
        if (r is null)
            return ConsultaQr.Error(error!, expirada);
        IReadOnlyDictionary<string, string>? c = r.Registros("contenidoQr").FirstOrDefault();
        return c is null
            ? ConsultaQr.Error(NoSePudoConsultarQr)
            : new ConsultaQr(true, Mensaje(r, ""), new Comercio(Valor(c, "nombre"), Valor(c, "ruc"), Valor(c, "direccion"), Valor(c, "contenidoQr")));
    }

    /// <summary>
    /// Pays a merchant from the Cliente's session account (the server takes it from the token).
    /// The same claveIdempotencia returns the original payment instead of paying twice.
    /// </summary>
    public Task<ResultadoPago> PagarQrAsync(string token, string contenidoQr, decimal importe, string claveIdempotencia)
        => PagoAsync(Peticion("pagarQr")
            .Parametro("token", token)
            .Parametro("contenidoQr", contenidoQr)
            .Parametro("importe", importe)
            .Parametro("claveIdempotencia", claveIdempotencia), NoSePudoRegistrarPago);

    /// <summary>One payment by reference (a Cliente only sees their own).</summary>
    public Task<ResultadoPago> ConsultarPagoAsync(string token, string referencia)
        => PagoAsync(Peticion("consultarPago")
            .Parametro("token", token)
            .Parametro("referencia", referencia), NoSePudoConsultarPago);

    /// <summary>Payments of an account, newest first (Cliente: own; Empleado: given account or blank = recent).</summary>
    public async Task<HistorialPagos> HistorialPagosAsync(string token, string cuenta)
    {
        (SoapLectorRespuesta? r, string? error, bool expirada) = await LlamarAsync(Peticion("historialPagos")
            .Parametro("token", token)
            .Parametro("cuenta", cuenta), NoSePudoConsultarHistorial);
        return r is null
            ? HistorialPagos.Error(error!, expirada)
            : new HistorialPagos(true, r.Texto("mensaje") ?? "", HistorialPagos.RecientesPrimero(r.Registros("referencia").Select(Pago)));
    }

    /// <summary>Reverses a PAGADO payment (Empleado); the reason is stored for the audit.</summary>
    public Task<ResultadoPago> AnularPagoAsync(string token, string referencia, string motivo)
        => PagoAsync(Peticion("anularPago")
            .Parametro("token", token)
            .Parametro("referencia", referencia)
            .Parametro("motivo", motivo), NoSePudoAnular);

    // Without the receipt there is nothing to show, even if estado says OK
    private async Task<ResultadoPago> PagoAsync(SoapConstructorPeticion peticion, string sinPago)
    {
        (SoapLectorRespuesta? r, string? error, bool expirada) = await LlamarAsync(peticion, sinPago);
        if (r is null)
            return ResultadoPago.Error(error!, expirada);
        IReadOnlyDictionary<string, string>? p = r.Registros("referencia").FirstOrDefault();
        return p is null ? ResultadoPago.Error(sinPago) : new ResultadoPago(true, Mensaje(r, sinPago), Pago(p));
    }

    /// <summary>The OK answer, or null with the message to show (and whether the token was rejected).</summary>
    private async Task<(SoapLectorRespuesta? Respuesta, string? Error, bool SesionExpirada)> LlamarAsync(
        SoapConstructorPeticion peticion, string porDefecto)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(peticion);
            if (respuesta.Estado() is null)
                return (null, RespuestaIncompleta, false);
            if (respuesta.EsOk())
                return (respuesta, null, false);
            string mensaje = MensajeServidor(respuesta.Texto("mensaje"), porDefecto);
            return (null, mensaje, EsTokenInvalido(mensaje));
        }
        catch (TaskCanceledException)
        {
            // HttpClient.Timeout (15 s) expired: the server may have done it anyway
            return (null, SinRespuestaATiempo, false);
        }
        catch (Exception e)
        {
            return (null, Mensaje(e), false);
        }
    }

    private static string Mensaje(SoapLectorRespuesta r, string porDefecto) => MensajeServidor(r.Texto("mensaje"), porDefecto);

    private static Establecimiento Establecimiento(IReadOnlyDictionary<string, string> e) => new(
        Valor(e, "nombre"), Valor(e, "ruc"), Valor(e, "direccion"), Valor(e, "telefono"), Valor(e, "correo"),
        Valor(e, "cuentaReceptora"), Valor(e, "estadoEstablecimiento"), Valor(e, "empleadoRegistro"),
        Formatos.Fecha(Valor(e, "fechaRegistro")), Valor(e, "contenidoQr"));

    private static Pago Pago(IReadOnlyDictionary<string, string> p) => new(
        Valor(p, "referencia"), Formatos.Fecha(Valor(p, "fecha")), Valor(p, "comercio"), Valor(p, "ruc"),
        Valor(p, "cuentaOrigen"), Formatos.Decimal(Valor(p, "importe")), Valor(p, "moneda"), Valor(p, "estadoPago"),
        Formatos.NumeroMovimiento(Valor(p, "numeroMovimiento")), Formatos.Decimal(Valor(p, "nuevoSaldo")),
        Valor(p, "anuladoPor"), Valor(p, "motivoAnulacion"), Formatos.Fecha(Valor(p, "fechaAnulacion")));

    private static string Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : "";

    private static string? Opcional(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
