using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

/// <summary>Client-side access to the SOAP AgenciaWebService (consultarAgencias, RF09).</summary>
public class AgenciaService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioAgencia, RutasSoap.ContratoAgencia)
{
    public const string NoSePudoConsultar = "No se pudieron consultar las agencias";

    /// <summary>All agencies, in the order the server gives them.</summary>
    public async Task<AgenciasResultado> ConsultarAgenciasAsync(string token)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarAgencias")
                .Parametro("token", token));
            if (respuesta.Estado() is null)
                return AgenciasResultado.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoConsultar);
                return AgenciasResultado.Error(mensaje, EsTokenInvalido(mensaje));
            }

            // Each agency is a record that has a "latitud" field
            var agencias = respuesta.Registros("latitud")
                .Select(registro => new AgenciaConsultada(
                    int.TryParse(Valor(registro, "id"), out int id) ? id : 0,
                    Valor(registro, "nombre") ?? "",
                    Valor(registro, "direccion") ?? "",
                    Coordenada(Valor(registro, "latitud")),
                    Coordenada(Valor(registro, "longitud"))))
                .ToList();

            return new AgenciasResultado(true, respuesta.Texto("mensaje") ?? "", agencias);
        }
        catch (Exception e)
        {
            return AgenciasResultado.Error(Mensaje(e));
        }
    }

    private static double? Coordenada(string? texto)
    {
        decimal? valor = Formatos.Decimal(texto);
        return valor is null ? null : (double)valor.Value;
    }

    private static string? Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : null;
}
