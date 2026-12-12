using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Agencias del banco. Nunca lanza al cliente: responde estado y mensaje; un token
  /// inválido da «Token inválido o sesión expirada».
  /// </summary>
  public class AgenciaWebService : IAgenciaWebService
  {
    // Sin token. Solo agencias ACTIVA con coordenadas válidas y sin datos administrativos.
    public ConsultaAgenciasPublicasResponseDTO ListarAgenciasActivas()
    {
      try
      {
        ConsultaAgenciasPublicasResponseDTO respuesta = new ConsultaAgenciasPublicasResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de agencias exitosa"
        };
        foreach (Agencia a in AgenciaController.ListarAgenciasActivas())
          respuesta.Agencias.Add(AgenciaPublicaDTO.Desde(a));
        return respuesta;
      }
      catch (Exception e)
      {
        return new ConsultaAgenciasPublicasResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Solo Empleado. La agencia queda ACTIVA.
    public AgenciaResponseDTO RegistrarAgencia(
      string token, string codigo, string nombre, string direccion, string ciudad, string provincia, string telefono,
      string correo, decimal? latitud, decimal? longitud, string horario, string servicios
    )
    {
      try
      {
        Agencia a = AgenciaController.RegistrarAgencia(
          TokenService.GetSesion(token), codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud,
          longitud, horario, servicios
        );
        return Respuesta(a, "Agencia registrada correctamente");
      }
      catch (Exception e)
      {
        return new AgenciaResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Solo Empleado. Todas las agencias, activas e inactivas.
    public ConsultaAgenciasResponseDTO ListarAgencias(string token)
    {
      try
      {
        ConsultaAgenciasResponseDTO respuesta = new ConsultaAgenciasResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de agencias exitosa"
        };
        foreach (Agencia a in AgenciaController.ListarAgencias(TokenService.GetSesion(token)))
          respuesta.Agencias.Add(AgenciaDTO.Desde(a));
        return respuesta;
      }
      catch (Exception e)
      {
        return new ConsultaAgenciasResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Solo Empleado. estado: ACTIVA o INACTIVA.
    public AgenciaResponseDTO CambiarEstadoAgencia(string token, string codigo, string estado)
    {
      try
      {
        Agencia a = AgenciaController.CambiarEstadoAgencia(TokenService.GetSesion(token), codigo, estado);
        return Respuesta(a, "Estado de la agencia actualizado correctamente");
      }
      catch (Exception e)
      {
        return new AgenciaResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    private static AgenciaResponseDTO Respuesta(Agencia a, string mensaje)
    {
      return new AgenciaResponseDTO { Estado = EstadosEnum.OK, Mensaje = mensaje, Agencia = AgenciaDTO.Desde(a) };
    }
  }
}
