using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  /// <summary>Respuesta de consultarCuentas: las cuentas propias del usuario del token (RF04/RF05).</summary>
  public class ConsultaCuentasResponseDTO : ResponseDTO
  {
    public List<CuentaDTO> Cuentas { get; set; } = new List<CuentaDTO>();
  }
}
