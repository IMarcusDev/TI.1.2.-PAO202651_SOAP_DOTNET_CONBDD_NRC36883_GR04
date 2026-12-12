using System.ServiceModel;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Conversión de moneda (RQF-010 y RQF-011). listarMonedas no pide token.</summary>
  [ServiceContract]
  public interface IConversionWebService
  {
    [OperationContract(Name = "listarMonedas")]
    ConsultaMonedasResponseDTO ListarMonedas();

    [OperationContract(Name = "convertirMonto")]
    ConversionResponseDTO ConvertirMonto(string token, string cuenta, decimal importe, string monedaDestino);
  }
}
