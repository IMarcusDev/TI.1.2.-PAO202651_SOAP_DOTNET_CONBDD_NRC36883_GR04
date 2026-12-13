using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using System.Text.Json.Nodes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Integracion;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Rutas en auto con el servidor público de OSRM (10 s, un intento). NoRoute → «No se encontró una ruta
/// hacia la agencia»; cualquier otro fallo → «No fue posible calcular la ruta, intente más tarde».
/// El HttpClient se inyecta para probarlo sin red.
/// </summary>
public class OsrmProveedor(HttpClient http, string baseUrl = AgenciasLogica.Osrm) : IProveedorRutas
{
    /// <summary>Cliente HTTP con el User-Agent propio que pide la política de OSM y la espera de ECUD8.</summary>
    public static HttpClient CrearCliente(string agenteUsuario, HttpMessageHandler? manejador = null)
    {
        var cliente = manejador is null ? new HttpClient() : new HttpClient(manejador);
        cliente.Timeout = AgenciasLogica.TiempoEsperaOsrm;
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(agenteUsuario);
        return cliente;
    }

    public async Task<Resultado<ResumenRutas>> CalcularAsync(double latitudOrigen, double longitudOrigen, Agencia destino)
    {
        try
        {
            using HttpResponseMessage respuesta = await http.GetAsync(
                AgenciasLogica.UrlRuta(latitudOrigen, longitudOrigen, destino, baseUrl));
            string cuerpo = await respuesta.Content.ReadAsStringAsync();
            JsonObject? json = string.IsNullOrWhiteSpace(cuerpo) ? null : JsonNode.Parse(cuerpo) as JsonObject;
            if (json is null || ((int)respuesta.StatusCode >= 400 && json["code"]?.GetValue<string>() != "NoRoute"))
                return Resultado<ResumenRutas>.Error(AgenciasLogica.RutaNoDisponible);
            ResumenRutas? rutas = AgenciasLogica.ResumirRutas(json);
            return rutas is null
                ? Resultado<ResumenRutas>.Error(AgenciasLogica.SinRuta)
                : Resultado<ResumenRutas>.Ok(rutas, "");
        }
        catch (Exception)
        {
            return Resultado<ResumenRutas>.Error(AgenciasLogica.RutaNoDisponible);
        }
    }
}
