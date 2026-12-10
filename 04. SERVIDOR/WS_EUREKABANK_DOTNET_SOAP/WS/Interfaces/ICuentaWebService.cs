using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  [ServiceContract]
  public interface ICuentaWebService
  {
    // Nuevo servicio (RF04/RF05): no cambia los contratos existentes.
    // No recibe número de cuenta: la cuenta sale del token (S5, sin IDOR).
    [OperationContract(Name = "consultarCuentas")]
    ConsultaCuentasResponseDTO ConsultarCuentas(string token);
  }
}
