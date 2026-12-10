using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  public class AgenciaWebService : IAgenciaWebService
  {
    private readonly AgenciaRepository _agencias;

    public AgenciaWebService(AgenciaRepository agencias)
    {
      _agencias = agencias;
    }

    public ConsultaAgenciasResponseDTO ConsultarAgencias(string token)
    {
      // Cualquier sesión válida (cliente o empleado) puede ver las agencias.
      if (!TokenService.ValidateToken(token))
        return new ConsultaAgenciasResponseDTO
        {
          Estado = EstadosEnum.ERROR,
          Mensaje = "Token inválido o sesión expirada"
        };

      try
      {
        var agencias = _agencias.ConsultarAgencias();
        return new ConsultaAgenciasResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de agencias exitosa",
          Agencias = agencias.Select(AgenciaDTO.FromAgencia).ToList()
        };
      }
      catch (Exception)
      {
        return new ConsultaAgenciasResponseDTO
        {
          Estado = EstadosEnum.ERROR,
          Mensaje = "No se pudieron consultar las agencias"
        };
      }
    }
  }
}
