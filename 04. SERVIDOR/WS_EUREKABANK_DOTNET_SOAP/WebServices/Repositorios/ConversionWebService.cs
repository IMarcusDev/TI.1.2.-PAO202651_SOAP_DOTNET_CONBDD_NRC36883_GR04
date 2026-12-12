using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Conversión de moneda. Nunca lanza al cliente: responde estado y mensaje del ECUD.</summary>
  public class ConversionWebService : IConversionWebService
  {
    public ConsultaMonedasResponseDTO ListarMonedas()
    {
      ConsultaMonedasResponseDTO respuesta = new ConsultaMonedasResponseDTO
      {
        Estado = EstadosEnum.OK,
        Mensaje = ConversionController.MONEDAS_OK
      };
      foreach (KeyValuePair<string, string> m in ConversionController.ListarMonedas())
        respuesta.Monedas.Add(new MonedaDTO { Codigo = m.Key, Nombre = m.Value });
      return respuesta;
    }

    public ConversionResponseDTO ConvertirMonto(string token, string cuenta, decimal importe, string monedaDestino)
    {
      try
      {
        return ConversionResponseDTO.Desde(
          ConversionController.ConvertirMonto(TokenService.GetSesion(token), cuenta, importe, monedaDestino)
        );
      }
      catch (Exception e)
      {
        return new ConversionResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }
  }
}
