using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

/// <summary>
/// Client-side access to the SOAP MovimientoWebService. Every operation needs the login token.
/// Only the ERS operations are used (registrar*, consultarMovimientos), never the old
/// deposito / retiro / transferencia with a double amount.
/// </summary>
public class MovimientoService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioMovimiento, RutasSoap.ContratoMovimiento)
{
    public const string NoSePudoRegistrar = "No se pudo registrar la operación, intente nuevamente";
    public const string NoSePudoConsultar = "No se pudieron consultar los movimientos";
    // revisado y aprobado por Marcos Escobar
    public const string NoSePudoCotizar = "No se pudo cotizar la transferencia";

    /// <summary>Deposit into any account (employee only); the server takes the employee from the token.</summary>
    public Task<MovimientoResultado> RegistrarDepositoAsync(string token, string cuenta, decimal importe)
        => RegistrarAsync(Peticion("registrarDeposito")
            .Parametro("token", token)
            .Parametro("cuenta", cuenta)
            .Parametro("importe", importe));

    /// <summary>Withdrawal; clave is the account key for an employee and "" for a Cliente.</summary>
    public Task<MovimientoResultado> RegistrarRetiroAsync(string token, string cuenta, decimal importe, string clave)
        => RegistrarAsync(Peticion("registrarRetiro")
            .Parametro("token", token)
            .Parametro("cuenta", cuenta)
            .Parametro("importe", importe)
            .Parametro("clave", clave));

    /// <summary>Transfer; clave is the source account key for an employee and "" for a Cliente.</summary>
    public Task<MovimientoResultado> RegistrarTransferenciaAsync(string token, string cuentaOrigen,
        string cuentaDestino, decimal importe, string clave)
        => RegistrarAsync(Peticion("registrarTransferencia")
            .Parametro("token", token)
            .Parametro("cuentaOrigen", cuentaOrigen)
            .Parametro("cuentaDestino", cuentaDestino)
            .Parametro("importe", importe)
            .Parametro("clave", clave));

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Quote of a transfer (ECUD3, alternative flow 11): the server validates it like the transfer
    /// (without the key) and, between accounts of different currencies, answers the rate, its date
    /// and the amount the destination will receive. Nothing is stored.
    /// </summary>
    public async Task<Cotizacion> CotizarTransferenciaAsync(string token, string cuentaOrigen,
        string cuentaDestino, decimal importe)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("cotizarTransferencia")
                .Parametro("token", token)
                .Parametro("cuentaOrigen", cuentaOrigen)
                .Parametro("cuentaDestino", cuentaDestino)
                .Parametro("importe", importe));
            if (respuesta.Estado() is null)
                return Cotizacion.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoCotizar);
                return Cotizacion.Error(mensaje, EsTokenInvalido(mensaje));
            }
            return new Cotizacion(true, respuesta.Texto("mensaje") ?? "",
                EsVerdadero(respuesta.Texto("conversion")),
                Formatos.Decimal(respuesta.Texto("importe")),
                Formatos.Codigo(respuesta.Texto("monedaOrigen")),
                Formatos.Codigo(respuesta.Texto("monedaDestino")),
                Formatos.Decimal(respuesta.Texto("tasa")),
                respuesta.Texto("fechaTasa") ?? "",
                Formatos.Decimal(respuesta.Texto("importeConvertido")));
        }
        catch (Exception e)
        {
            return Cotizacion.Error(Mensaje(e));
        }
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Currency of an account (USD, EUR, JPY or RUB) taken from consultarMovimientos, or null when it
    /// cannot be read (unknown account, no connection, expired session...): the caller then shows no
    /// code and the server validates as always.
    /// </summary>
    public async Task<string?> MonedaDeCuentaAsync(string token, string cuenta)
    {
        HistorialCuenta historial = await ConsultarMovimientosAsync(token, cuenta);
        if (!historial.Ok || historial.Cuenta is null)
            return null;
        string moneda = Formatos.Codigo(historial.Cuenta.Moneda);
        return moneda.Length == 0 ? null : moneda;
    }

    /// <summary>Account data and movement history, formatted for the view.</summary>
    public async Task<HistorialCuenta> ConsultarMovimientosAsync(string token, string cuenta)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarMovimientos")
                .Parametro("token", token)
                .Parametro("cuenta", cuenta));
            if (respuesta.Estado() is null)
                return HistorialCuenta.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoConsultar);
                return HistorialCuenta.Error(mensaje, EsTokenInvalido(mensaje));
            }

            string? numero = respuesta.Texto("numeroCuenta");
            var datosCuenta = new CuentaConsultada(
                string.IsNullOrEmpty(numero) ? cuenta : numero,
                respuesta.Texto("titular") ?? "",
                respuesta.Texto("moneda") ?? "",
                Formatos.Decimal(respuesta.Texto("saldo")),
                respuesta.Texto("estadoCuenta") ?? "");

            // revisado y aprobado por Marcos Escobar: every amount is in the currency of the account
            string moneda = Formatos.Codigo(datosCuenta.Moneda);
            IEnumerable<MovimientoConsultado> filas = respuesta.Registros("numeroMovimiento")
                .Select(registro => new MovimientoConsultado(
                    Formatos.NumeroMovimiento(Valor(registro, "numeroMovimiento")),
                    Formatos.Fecha(Valor(registro, "fecha")),
                    Valor(registro, "tipoMovimiento"),
                    Valor(registro, "accion"),
                    Formatos.Decimal(Valor(registro, "importe")),
                    Formatos.Referencia(Valor(registro, "cuentaReferencia")),
                    // revisado y aprobado por Marcos Escobar: counterpart of a transfer between
                    // currencies; importe is already in the currency of the queried account
                    Formatos.Contraparte(Formatos.Decimal(Valor(registro, "importeOrigen")),
                        Valor(registro, "monedaOrigen"), Formatos.Decimal(Valor(registro, "importeConvertido")),
                        Valor(registro, "monedaDestino"), Formatos.Decimal(Valor(registro, "tasa")),
                        Valor(registro, "fechaTasa")),
                    moneda));

            return new HistorialCuenta(true, respuesta.Texto("mensaje") ?? "", datosCuenta, filas);
        }
        catch (Exception e)
        {
            return HistorialCuenta.Error(Mensaje(e));
        }
    }

    private async Task<MovimientoResultado> RegistrarAsync(SoapConstructorPeticion peticion)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(peticion);
            if (respuesta.Estado() is null)
                return MovimientoResultado.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoRegistrar);
                return MovimientoResultado.Error(mensaje, EsTokenInvalido(mensaje));
            }

            var resultado = new MovimientoResultado(true,
                respuesta.Texto("mensaje") ?? "",
                respuesta.Texto("numeroMovimiento") ?? "",
                Formatos.Decimal(respuesta.Texto("nuevoSaldo")));
            // revisado y aprobado por Marcos Escobar: a transfer between currencies also answers the
            // credited amount, the rate and its date the server applied
            decimal? convertido = Formatos.Decimal(respuesta.Texto("importeConvertido"));
            if (!EsVerdadero(respuesta.Texto("conversion")) || convertido is null)
                return resultado;
            return resultado with
            {
                MonedaOrigen = Formatos.Codigo(respuesta.Texto("monedaOrigen")),
                Acreditado = Formatos.Dinero(convertido, respuesta.Texto("monedaDestino")),
                Tasa = $"{Formatos.Tasa(Formatos.Decimal(respuesta.Texto("tasa")))} al {Formatos.Dia(respuesta.Texto("fechaTasa"))}",
            };
        }
        catch (Exception e)
        {
            // Never retried automatically, so a movement is not registered twice.
            return MovimientoResultado.Error(Mensaje(e));
        }
    }

    // revisado y aprobado por Marcos Escobar: booleans arrive as "true" / "false"
    private static bool EsVerdadero(string? texto) => string.Equals(texto?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

    private static string Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : "";
}
