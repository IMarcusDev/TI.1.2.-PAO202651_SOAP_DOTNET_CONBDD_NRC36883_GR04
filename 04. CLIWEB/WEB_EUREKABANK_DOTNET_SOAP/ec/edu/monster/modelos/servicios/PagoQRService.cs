using System.Globalization;
using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

/// <summary>Client-side access to the SOAP PagoQRWebService (Parte Práctica Dos).</summary>
public class PagoQRService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioPagoQR, RutasSoap.ContratoPagoQR)
{
    public const string NoSePudoCrear = "No se pudo crear la solicitud QR";
    public const string NoSePudoConsultar = "No se pudo consultar la solicitud QR";
    public const string NoSePudoPagar = "No se pudo registrar el pago QR";
    public const string NoSePudoConsultarPagos = "No se pudieron consultar los pagos QR";
    public const string NoSePudoConsultarEstablecimientos = "No se pudieron consultar los establecimientos";

    public async Task<PagoQRResultado<List<EstablecimientoQR>>> ConsultarEstablecimientosAsync(string token)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarEstablecimientos")
                .Parametro("token", token));
            if (respuesta.Estado() is null)
                return PagoQRResultado<List<EstablecimientoQR>>.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<List<EstablecimientoQR>>(respuesta, NoSePudoConsultarEstablecimientos);

            var establecimientos = respuesta.Registros("activo")
                .Select(r => new EstablecimientoQR(
                    int.TryParse(Valor(r, "id"), out int id) ? id : 0,
                    Valor(r, "nombre") ?? "",
                    string.Equals(Valor(r, "activo"), "true", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            return new PagoQRResultado<List<EstablecimientoQR>>(true, respuesta.Texto("mensaje") ?? "", false, establecimientos);
        }
        catch (Exception e)
        {
            return PagoQRResultado<List<EstablecimientoQR>>.Error(Mensaje(e));
        }
    }

    public async Task<PagoQRResultado<SolicitudQR>> CrearSolicitudAsync(string token, int idEstablecimiento, decimal importe)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("crearSolicitudQR")
                .Parametro("token", token)
                .Parametro("idEstablecimiento", idEstablecimiento.ToString(CultureInfo.InvariantCulture))
                .Parametro("importe", importe.ToString("0.00", CultureInfo.InvariantCulture)));
            if (respuesta.Estado() is null)
                return PagoQRResultado<SolicitudQR>.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<SolicitudQR>(respuesta, NoSePudoCrear);

            return new PagoQRResultado<SolicitudQR>(true, respuesta.Texto("mensaje") ?? "", false, LeerSolicitud(respuesta));
        }
        catch (Exception e)
        {
            return PagoQRResultado<SolicitudQR>.Error(Mensaje(e));
        }
    }

    public async Task<PagoQRResultado<SolicitudQR>> ConsultarSolicitudAsync(string token, string tokenSolicitud)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarSolicitudQR")
                .Parametro("token", token)
                .Parametro("tokenSolicitud", tokenSolicitud));
            if (respuesta.Estado() is null)
                return PagoQRResultado<SolicitudQR>.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<SolicitudQR>(respuesta, NoSePudoConsultar);

            return new PagoQRResultado<SolicitudQR>(true, respuesta.Texto("mensaje") ?? "", false, LeerSolicitud(respuesta));
        }
        catch (Exception e)
        {
            return PagoQRResultado<SolicitudQR>.Error(Mensaje(e));
        }
    }

    public async Task<PagoQRResultado<ComprobanteQR>> PagarAsync(string token, string tokenSolicitud, string cuentaOrigen, string clave)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("pagarSolicitudQR")
                .Parametro("token", token)
                .Parametro("tokenSolicitud", tokenSolicitud)
                .Parametro("cuentaOrigen", cuentaOrigen)
                .Parametro("clave", clave));
            if (respuesta.Estado() is null)
                return PagoQRResultado<ComprobanteQR>.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<ComprobanteQR>(respuesta, NoSePudoPagar);

            var comprobante = new ComprobanteQR(
                int.TryParse(respuesta.Texto("idPago"), out int idPago) ? idPago : 0,
                respuesta.Texto("referencia") ?? "",
                respuesta.Texto("comercio") ?? "",
                Decimal(respuesta.Texto("importe")),
                cuentaOrigen,
                Fecha(respuesta.Texto("fechaPago")),
                Decimal(respuesta.Texto("nuevoSaldo")));
            return new PagoQRResultado<ComprobanteQR>(true, respuesta.Texto("mensaje") ?? "", false, comprobante);
        }
        catch (Exception e)
        {
            return PagoQRResultado<ComprobanteQR>.Error(Mensaje(e));
        }
    }

    public async Task<PagoQRResultado<List<PagoQRHistorial>>> ConsultarPagosAsync(string token, string cuenta)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarPagosQR")
                .Parametro("token", token)
                .Parametro("cuenta", cuenta));
            if (respuesta.Estado() is null)
                return PagoQRResultado<List<PagoQRHistorial>>.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<List<PagoQRHistorial>>(respuesta, NoSePudoConsultarPagos);

            var pagos = respuesta.Registros("referencia")
                .Select(r => new PagoQRHistorial(
                    int.TryParse(Valor(r, "idPago"), out int id) ? id : 0,
                    Valor(r, "referencia") ?? "",
                    Valor(r, "comercio") ?? "",
                    Decimal(Valor(r, "importe")),
                    Fecha(Valor(r, "fechaPago")),
                    Valor(r, "estado") ?? ""))
                .ToList();
            return new PagoQRResultado<List<PagoQRHistorial>>(true, respuesta.Texto("mensaje") ?? "", false, pagos);
        }
        catch (Exception e)
        {
            return PagoQRResultado<List<PagoQRHistorial>>.Error(Mensaje(e));
        }
    }

    private PagoQRResultado<T> Fallo<T>(SoapLectorRespuesta respuesta, string porDefecto)
    {
        string mensaje = MensajeServidor(respuesta.Texto("mensaje"), porDefecto);
        return PagoQRResultado<T>.Error(mensaje, EsTokenInvalido(mensaje));
    }

    private static SolicitudQR LeerSolicitud(SoapLectorRespuesta respuesta) => new(
        respuesta.Texto("token") ?? "",
        int.TryParse(respuesta.Texto("idEstablecimiento"), out int id) ? id : 0,
        respuesta.Texto("comercio") ?? "",
        Decimal(respuesta.Texto("importe")),
        Fecha(respuesta.Texto("fechaExpiracion")),
        respuesta.Texto("estadoSolicitud") ?? "",
        string.Equals(respuesta.Texto("vigente"), "true", StringComparison.OrdinalIgnoreCase));

    private static decimal Decimal(string? texto)
        => decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valor) ? valor : 0m;

    private static DateTime Fecha(string? texto)
        => DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime valor) ? valor : default;

    private static string? Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : null;
}
