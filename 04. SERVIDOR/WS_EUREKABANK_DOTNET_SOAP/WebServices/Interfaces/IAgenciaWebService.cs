using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Agencias del banco (ECUD7 y ECUD9). listarAgenciasActivas no pide token.</summary>
  [ServiceContract]
  public interface IAgenciaWebService
  {
    [OperationContract(Name = "listarAgenciasActivas")]
    ConsultaAgenciasPublicasResponseDTO ListarAgenciasActivas();

    [OperationContract(Name = "registrarAgencia")]
    AgenciaResponseDTO RegistrarAgencia(
      string token,
      string codigo,
      string nombre,
      string direccion,
      string ciudad,
      string provincia,
      string telefono,
      string correo,
      decimal? latitud,
      decimal? longitud,
      string horario,
      string servicios
    );

    [OperationContract(Name = "listarAgencias")]
    ConsultaAgenciasResponseDTO ListarAgencias(string token);

    [OperationContract(Name = "cambiarEstadoAgencia")]
    AgenciaResponseDTO CambiarEstadoAgencia(string token, string codigo, string estado);
  }
}
