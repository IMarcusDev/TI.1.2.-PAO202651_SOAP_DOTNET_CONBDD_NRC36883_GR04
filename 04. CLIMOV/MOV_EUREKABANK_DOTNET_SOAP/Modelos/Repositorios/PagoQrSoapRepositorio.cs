using MOV_EUREKABANK_DOTNET_SOAP.Config;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Soap;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Repositorios;

// revisado y aprobado por Marcos Escobar
/// <summary>PagoQrWebService: comercio del QR, pago, historial. Establecimientos y anulación son del web.</summary>
public class PagoQrSoapRepositorio(string urlBase, SoapTransporte transporte, IVerificadorRed red)
    : RepositorioSoap(urlBase, SoapConfig.ServicioPagoQr, SoapConfig.ContratoPagoQr, transporte, red), IPagoQrRepositorio
{
    public const string QrNoValido = "El código QR no es válido";
    public const string NoSePudoPagar = "No se pudo procesar el pago, intente nuevamente";
    public const string NoSePudoConsultarHistorial = "No se pudo consultar el historial de pagos";

    public Task<Resultado<Comercio>> ConsultarQrAsync(string token, string contenidoQr)
        => InvocarAsync(Peticion("consultarQr").Parametro("token", token).Parametro("contenidoQr", contenidoQr),
            QrNoValido,
            r => new Comercio(TextoOVacio(r.Texto("nombre")), TextoOVacio(r.Texto("ruc")),
                              TextoOVacio(r.Texto("direccion")), TextoOVacio(r.Texto("contenidoQr"))));

    // ECUD3 FA10: no se reintenta automáticamente; la clave de idempotencia evita el doble cobro si se repite a mano.
    public Task<Resultado<Pago>> PagarQrAsync(string token, string contenidoQr, decimal importe, string claveIdempotencia)
        => InvocarAsync(Peticion("pagarQr")
                .Parametro("token", token)
                .Parametro("contenidoQr", contenidoQr)
                .Parametro("importe", importe)
                .Parametro("claveIdempotencia", claveIdempotencia),
            NoSePudoPagar,
            r => PagoDesde(nombre => r.Texto(nombre)));

    public Task<Resultado<IReadOnlyList<Pago>>> HistorialPagosAsync(string token, string cuenta)
        => InvocarAsync<IReadOnlyList<Pago>>(Peticion("historialPagos").Parametro("token", token).Parametro("cuenta", cuenta),
            NoSePudoConsultarHistorial,
            r => r.Registros("referencia").Select(p => PagoDesde(nombre => Valor(p, nombre))).ToList());

    private static Pago PagoDesde(Func<string, string?> campo) => new(
        TextoOVacio(campo("referencia")),
        TextoOVacio(campo("fecha")),
        TextoOVacio(campo("comercio")),
        TextoOVacio(campo("ruc")),
        TextoOVacio(campo("cuentaOrigen")),
        Decimal(campo("importe")),
        TextoOVacio(campo("moneda")),
        TextoOVacio(campo("estadoPago")),
        TextoOVacio(campo("numeroMovimiento")),
        Decimal(campo("nuevoSaldo")));
}
