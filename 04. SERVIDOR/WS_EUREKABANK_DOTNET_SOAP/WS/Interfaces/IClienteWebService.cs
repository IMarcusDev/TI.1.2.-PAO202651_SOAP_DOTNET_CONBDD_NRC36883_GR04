using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  [ServiceContract]
  public interface IClienteWebService
  {
    // Nuevo servicio (RF02/RF03): solo el empleado puede usarlo.
    [OperationContract(Name = "consultarClientes")]
    ConsultaClientesResponseDTO ConsultarClientes(string token);

    [OperationContract(Name = "registrarCliente")]
    RegistrarClienteResponseDTO RegistrarCliente(
      string token,
      string cuenta,
      string usuario,
      string clave,
      string nombre,
      string apellido,
      string direccion,
      string dni
    );
  }
}
