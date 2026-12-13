using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;

// revisado y aprobado por Marcos Escobar
/// <summary>Agencias activas para el mapa (sin token). La administración es solo del web.</summary>
public interface IAgenciaRepositorio
{
    Task<Resultado<IReadOnlyList<Agencia>>> ListarAgenciasActivasAsync();
}
