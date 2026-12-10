using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  // Nuevo servicio (Parte Práctica Dos): no cambia los contratos existentes.
  [ServiceContract]
  public interface IPagoQRWebService
  {
    [OperationContract(Name = "consultarEstablecimientos")]
    EstablecimientosResponseDTO ConsultarEstablecimientos(string token);

    [OperationContract(Name = "crearSolicitudQR")]
    SolicitudQRResponseDTO CrearSolicitudQR(string token, int idEstablecimiento, decimal importe);

    [OperationContract(Name = "consultarSolicitudQR")]
    SolicitudQRResponseDTO ConsultarSolicitudQR(string token, string tokenSolicitud);

    [OperationContract(Name = "pagarSolicitudQR")]
    PagoQRResponseDTO PagarSolicitudQR(string token, string tokenSolicitud, string cuentaOrigen, string clave);

    [OperationContract(Name = "consultarPagosQR")]
    ConsultaPagosQRResponseDTO ConsultarPagosQR(string token, string cuenta);
  }
}
