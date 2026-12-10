using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  /// <summary>Cliente visto por el empleado. Nunca incluye la clave ni su hash.</summary>
  public class ClienteDTO
  {
    public string Cuenta { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Dni { get; set; } = "";
    public string Estado { get; set; } = "";
  }

  /// <summary>Respuesta de consultarClientes (RF03).</summary>
  public class ConsultaClientesResponseDTO : ResponseDTO
  {
    public List<ClienteDTO> Clientes { get; set; } = new List<ClienteDTO>();
  }

  /// <summary>Respuesta de registrarCliente (RF02).</summary>
  public class RegistrarClienteResponseDTO : ResponseDTO
  {
    public string NumeroCuenta { get; set; } = "";
  }
}
