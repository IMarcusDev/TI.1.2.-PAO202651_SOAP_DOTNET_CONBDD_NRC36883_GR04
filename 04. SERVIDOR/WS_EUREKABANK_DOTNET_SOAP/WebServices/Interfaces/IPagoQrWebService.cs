using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Pagos con códigos QR (ECUD12 a ECUD15).</summary>
  [ServiceContract]
  public interface IPagoQrWebService
  {
    [OperationContract(Name = "registrarEstablecimiento")]
    EstablecimientoResponseDTO RegistrarEstablecimiento(
      string token,
      string nombre,
      string ruc,
      string direccion,
      string telefono,
      string correo,
      string cuentaReceptora
    );

    [OperationContract(Name = "listarEstablecimientos")]
    ConsultaEstablecimientosResponseDTO ListarEstablecimientos(string token);

    [OperationContract(Name = "consultarQr")]
    ConsultaQrResponseDTO ConsultarQr(string token, string contenidoQr);

    [OperationContract(Name = "pagarQr")]
    PagoResponseDTO PagarQr(string token, string contenidoQr, decimal importe, string claveIdempotencia);

    [OperationContract(Name = "consultarPago")]
    PagoResponseDTO ConsultarPago(string token, string referencia);

    [OperationContract(Name = "historialPagos")]
    HistorialPagosResponseDTO HistorialPagos(string token, string cuenta);

    [OperationContract(Name = "anularPago")]
    PagoResponseDTO AnularPago(string token, string referencia, string motivo);
  }
}
