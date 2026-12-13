using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;

namespace MOV_EUREKABANK_DOTNET_SOAP.Controlador;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD7 y ECUD8 en el móvil: el mapa es público (sin sesión). Lista las agencias activas, las ordena por
/// distancia o por ciudad, filtra por el texto buscado y pide las rutas a OSRM. La administración es solo del web.
/// </summary>
public class AgenciaControlador(IAgenciaRepositorio repositorio, IProveedorRutas rutas)
{
    /// <summary>Agencias activas con coordenadas válidas (las demás no van al mapa ni a la lista).</summary>
    public async Task<Resultado<IReadOnlyList<Agencia>>> ListarParaMapaAsync()
    {
        Resultado<IReadOnlyList<Agencia>> resultado = await repositorio.ListarAgenciasActivasAsync();
        return resultado.Exito
            ? Resultado<IReadOnlyList<Agencia>>.Ok(AgenciasLogica.Validas(resultado.Datos), resultado.Mensaje)
            : resultado;
    }

    /// <summary>
    /// ECUD7 pasos 6 y 8: con ubicación, de la más cercana a la más lejana; sin ella, por ciudad y nombre.
    /// Después filtra por el texto buscado.
    /// </summary>
    public List<AgenciaUbicada> Ordenar(IEnumerable<Agencia> agencias, double? latitud, double? longitud, string? busqueda)
    {
        List<Agencia> validas = AgenciasLogica.Validas(agencias);
        List<AgenciaUbicada> ordenadas = AgenciasLogica.CoordenadasValidas(latitud, longitud)
            ? AgenciasLogica.OrdenarPorDistancia(validas, latitud!.Value, longitud!.Value)
            : AgenciasLogica.OrdenarPorCiudad(validas);
        return AgenciasLogica.Filtrar(ordenadas, busqueda);
    }

    /// <summary>ECUD8: rutas desde el origen (ubicación o punto elegido) hasta la agencia.</summary>
    public Task<Resultado<ResumenRutas>> CalcularRutasAsync(double? latitud, double? longitud, Agencia destino)
        => AgenciasLogica.CoordenadasValidas(latitud, longitud)
            ? rutas.CalcularAsync(latitud!.Value, longitud!.Value, destino)
            : Task.FromResult(Resultado<ResumenRutas>.Error(AgenciasLogica.CoordenadasInvalidas));
}
