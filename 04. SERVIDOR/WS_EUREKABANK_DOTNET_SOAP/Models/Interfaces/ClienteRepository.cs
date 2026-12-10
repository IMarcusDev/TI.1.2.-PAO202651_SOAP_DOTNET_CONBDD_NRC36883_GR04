using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  public abstract class ClienteRepository
  {
    public abstract List<ClienteDTO> ConsultarClientes();

    /// <summary>Crea cliente, perfil y cuenta en una sola transacción.</summary>
    public abstract void RegistrarCliente(ClienteRegistro cliente);
  }
}
