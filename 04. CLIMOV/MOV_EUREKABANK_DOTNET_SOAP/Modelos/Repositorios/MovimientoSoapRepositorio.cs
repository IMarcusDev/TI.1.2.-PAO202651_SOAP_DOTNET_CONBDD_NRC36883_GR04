using MOV_EUREKABANK_DOTNET_SOAP.Config;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Enums;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Soap;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Repositorios;

/// <summary>MovimientoWebService: consultarMovimientos (ECUD2), registrarDeposito/Retiro/Transferencia (ECUD3) y cotizarTransferencia (ECUD3 FA11).</summary>
public class MovimientoSoapRepositorio(string urlBase, SoapTransporte transporte, IVerificadorRed red)
    : RepositorioSoap(urlBase, SoapConfig.ServicioMovimiento, SoapConfig.ContratoMovimiento, transporte, red), IMovimientoRepositorio
{
    public const string NoSePudoRegistrar = "No se pudo registrar la operación, intente nuevamente";
    // revisado y aprobado por Marcos Escobar
    public const string NoSePudoCotizar = "No se pudo cotizar la transferencia";

    public async Task<Resultado<ConsultaMovimientos>> ConsultarMovimientosAsync(string token, string cuenta)
    {
        if (SinRed())
            return Resultado<ConsultaMovimientos>.Error(SoapErrores.SinConexion);

        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarMovimientos")
                .Parametro("token", token)
                .Parametro("cuenta", cuenta));
            if (respuesta.Estado() is null)
                return Resultado<ConsultaMovimientos>.Error(SoapErrores.RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<ConsultaMovimientos>(respuesta, "La cuenta no existe");

            string? numero = respuesta.Texto("numeroCuenta");
            var datosCuenta = new Cuenta(
                string.IsNullOrEmpty(numero) ? cuenta : numero,
                TextoOVacio(respuesta.Texto("titular")),
                TextoOVacio(respuesta.Texto("moneda")),
                Decimal(respuesta.Texto("saldo")),
                TextoOVacio(respuesta.Texto("estadoCuenta")));

            var movimientos = respuesta.Registros("numeroMovimiento")
                .Select(registro => new Movimiento(
                    Valor(registro, "numeroMovimiento"),
                    Valor(registro, "fecha"),
                    Valor(registro, "tipoMovimiento"),
                    Valor(registro, "accion"),
                    Decimal(Valor(registro, "importe")),
                    Valor(registro, "cuentaReferencia"),
                    // revisado y aprobado por Marcos Escobar: contraparte de una transferencia entre
                    // monedas; importe ya viene en la moneda de la cuenta consultada
                    Equivalente.De(Valor(registro, "monedaDestino"), Decimal(Valor(registro, "importeConvertido")),
                                   Decimal(Valor(registro, "tasa")), Valor(registro, "fechaTasa")),
                    Decimal(Valor(registro, "importeOrigen")),
                    Valor(registro, "monedaOrigen")))
                .ToList();

            return Resultado<ConsultaMovimientos>.Ok(new ConsultaMovimientos(datosCuenta, movimientos),
                TextoOVacio(respuesta.Texto("mensaje")));
        }
        catch (Exception e)
        {
            return Resultado<ConsultaMovimientos>.Error(SoapErrores.Mensaje(e));
        }
    }

    public async Task<Resultado<Comprobante>> RegistrarAsync(string token, SolicitudOperacion solicitud)
    {
        if (SinRed())
            return Resultado<Comprobante>.Error(SoapErrores.SinConexion);

        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(PeticionDe(token, solicitud));
            if (respuesta.Estado() is null)
                return Resultado<Comprobante>.Error(SoapErrores.RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<Comprobante>(respuesta, NoSePudoRegistrar);

            // revisado y aprobado por Marcos Escobar: una transferencia entre monedas también responde
            // la moneda de origen, lo acreditado, la tasa y su fecha que aplicó el servidor
            bool conversion = Verdadero(respuesta.Texto("conversion"));
            var comprobante = new Comprobante(solicitud.ConMoneda(respuesta.Texto("monedaOrigen")),
                TextoOVacio(respuesta.Texto("numeroMovimiento")),
                Decimal(respuesta.Texto("nuevoSaldo")),
                DateTime.Now,
                conversion
                    ? Equivalente.De(respuesta.Texto("monedaDestino"), Decimal(respuesta.Texto("importeConvertido")),
                                     Decimal(respuesta.Texto("tasa")), respuesta.Texto("fechaTasa"))
                    : null);
            return Resultado<Comprobante>.Ok(comprobante, TextoOVacio(respuesta.Texto("mensaje")));
        }
        catch (Exception e)
        {
            // ECUD3 FA10: no se reintenta automáticamente para no duplicar movimientos.
            return Resultado<Comprobante>.Error(SoapErrores.Mensaje(e));
        }
    }

    // revisado y aprobado por Marcos Escobar
    public async Task<Resultado<Cotizacion>> CotizarTransferenciaAsync(string token, string cuentaOrigen,
                                                                     string cuentaDestino, decimal importe)
    {
        if (SinRed())
            return Resultado<Cotizacion>.Error(SoapErrores.SinConexion);
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("cotizarTransferencia")
                .Parametro("token", token)
                .Parametro("cuentaOrigen", cuentaOrigen)
                .Parametro("cuentaDestino", cuentaDestino)
                .Parametro("importe", importe));
            if (respuesta.Estado() is null)
                return Resultado<Cotizacion>.Error(SoapErrores.RespuestaIncompleta);
            if (!respuesta.EsOk())
                return Fallo<Cotizacion>(respuesta, NoSePudoCotizar);

            return Resultado<Cotizacion>.Ok(new Cotizacion(Verdadero(respuesta.Texto("conversion")),
                Decimal(respuesta.Texto("importe")) ?? importe,
                TextoOVacio(respuesta.Texto("monedaOrigen")),
                TextoOVacio(respuesta.Texto("monedaDestino")),
                Decimal(respuesta.Texto("importeConvertido")),
                Decimal(respuesta.Texto("tasa")),
                TextoOVacio(respuesta.Texto("fechaTasa"))), TextoOVacio(respuesta.Texto("mensaje")));
        }
        catch (Exception e)
        {
            return Resultado<Cotizacion>.Error(SoapErrores.Mensaje(e));
        }
    }

    // revisado y aprobado por Marcos Escobar: los booleanos llegan como true / false
    private static bool Verdadero(string? texto) => string.Equals(texto?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

    private static SoapConstructorPeticion PeticionDe(string token, SolicitudOperacion solicitud)
    {
        // revisado y aprobado por Marcos Escobar: la conversión la decide el servidor por las monedas de
        // las dos cuentas; ya no hay moneda de recepción
        SoapConstructorPeticion peticion = Peticion(solicitud.Tipo.OperacionSoap()).Parametro("token", token);

        return solicitud.Tipo switch
        {
            TipoOperacion.Deposito => peticion
                .Parametro("cuenta", solicitud.Cuenta)
                .Parametro("importe", solicitud.Importe),
            TipoOperacion.Retiro => peticion
                .Parametro("cuenta", solicitud.Cuenta)
                .Parametro("importe", solicitud.Importe)
                .Parametro("clave", solicitud.Clave),
            _ => peticion
                .Parametro("cuentaOrigen", solicitud.Cuenta)
                .Parametro("cuentaDestino", solicitud.CuentaDestino)
                .Parametro("importe", solicitud.Importe)
                .Parametro("clave", solicitud.Clave),
        };
    }
}
