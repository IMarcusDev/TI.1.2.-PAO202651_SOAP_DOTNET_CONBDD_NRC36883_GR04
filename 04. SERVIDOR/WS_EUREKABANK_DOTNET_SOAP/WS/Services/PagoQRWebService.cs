using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  public class PagoQRWebService : IPagoQRWebService
  {
    public EstablecimientosResponseDTO ConsultarEstablecimientos(string token) =>
      Ejecutar(() => PagoQRController.ConsultarEstablecimientos(TokenService.GetSesion(token)),
        (mensaje) => new EstablecimientosResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = mensaje });

    public SolicitudQRResponseDTO CrearSolicitudQR(string token, int idEstablecimiento, decimal importe) =>
      Ejecutar(() => PagoQRController.CrearSolicitud(TokenService.GetSesion(token), idEstablecimiento, importe),
        (mensaje) => new SolicitudQRResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = mensaje });

    public SolicitudQRResponseDTO ConsultarSolicitudQR(string token, string tokenSolicitud) =>
      Ejecutar(() => PagoQRController.ConsultarSolicitud(TokenService.GetSesion(token), tokenSolicitud),
        (mensaje) => new SolicitudQRResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = mensaje });

    public PagoQRResponseDTO PagarSolicitudQR(string token, string tokenSolicitud, string cuentaOrigen, string clave) =>
      Ejecutar(() => PagoQRController.Pagar(TokenService.GetSesion(token), tokenSolicitud, cuentaOrigen, clave),
        (mensaje) => new PagoQRResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = mensaje });

    public ConsultaPagosQRResponseDTO ConsultarPagosQR(string token, string cuenta) =>
      Ejecutar(() => PagoQRController.ConsultarPagos(TokenService.GetSesion(token), cuenta),
        (mensaje) => new ConsultaPagosQRResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = mensaje });

    // Mensajes de dominio se muestran tal cual; SQL y cualquier otro error salen genéricos
    private static T Ejecutar<T>(Func<T> operacion, Func<string, T> error)
    {
      try
      {
        return operacion();
      }
      catch (PagoQRController.PagoQRException e)
      {
        return error(e.Message);
      }
      catch (SqlException)
      {
        return error(LoginController.SERVICIO_NO_DISPONIBLE);
      }
      catch (Exception)
      {
        return error("No se pudo completar la operación de pagos QR");
      }
    }
  }
}
