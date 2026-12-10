using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  [ServiceContract]
  public interface IAgenciaWebService
  {
    // Nuevo servicio (RF09): no cambia los contratos existentes de login ni de movimientos.
    [OperationContract(Name = "consultarAgencias")]
    ConsultaAgenciasResponseDTO ConsultarAgencias(string token);
  }
}
