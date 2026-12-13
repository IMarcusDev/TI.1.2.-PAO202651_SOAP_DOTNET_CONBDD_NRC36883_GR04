using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Client-side access to the SOAP ConversionWebService (ECUD10/11). The exchange rate is obtained
/// by the server (Frankfurter, 60-minute cache, never an expired rate): the web client never calls
/// the rates API. listarMonedas is public (no token); convertirMonto needs the session token.
/// Every failure comes back as Ok = false with a message to show.
/// </summary>
public class ConversionService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioConversion, RutasSoap.ContratoConversion)
{
    public const string NoSePudoConvertir = "No se pudo calcular la conversión";
    public const string NoSePudieronListar = "No se pudieron consultar las monedas";

    /// <summary>Currencies admitted by the server, with their names (no session needed).</summary>
    public async Task<ListaMonedas> ListarMonedasAsync()
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("listarMonedas"));
            if (respuesta.Estado() is null)
                return ListaMonedas.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
                return ListaMonedas.Error(MensajeServidor(respuesta.Texto("mensaje"), NoSePudieronListar));

            List<Moneda> monedas = respuesta.Registros("codigo")
                .Select(r => new Moneda(Valor(r, "codigo"), Valor(r, "nombre")))
                .Where(m => m.Codigo.Length > 0)
                .ToList();
            return new ListaMonedas(true, respuesta.Texto("mensaje") ?? "", monedas);
        }
        catch (Exception e)
        {
            return ListaMonedas.Error(Mensaje(e));
        }
    }

    /// <summary>Equivalent of importe USD in monedaDestino; informative, nothing is stored.</summary>
    public async Task<ResultadoConversion> ConvertirMontoAsync(string token, string cuenta, decimal importe, string monedaDestino)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("convertirMonto")
                .Parametro("token", token)
                .Parametro("cuenta", cuenta)
                .Parametro("importe", importe)
                .Parametro("monedaDestino", monedaDestino));
            if (respuesta.Estado() is null)
                return ResultadoConversion.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoConvertir);
                return ResultadoConversion.Error(mensaje, EsTokenInvalido(mensaje));
            }

            var conversion = new Conversion(
                Formatos.Decimal(respuesta.Texto("importe")),
                respuesta.Texto("monedaOrigen") ?? "USD",
                respuesta.Texto("monedaDestino") ?? monedaDestino,
                Formatos.Decimal(respuesta.Texto("tasa")),
                Formatos.Decimal(respuesta.Texto("importeConvertido")),
                respuesta.Texto("fechaTasa") ?? "",
                Formatos.Decimal(respuesta.Texto("saldoRestante")),
                respuesta.Texto("proveedor") ?? "");
            return new ResultadoConversion(true, respuesta.Texto("mensaje") ?? "", conversion);
        }
        catch (Exception e)
        {
            return ResultadoConversion.Error(Mensaje(e));
        }
    }

    private static string Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : "";
}
