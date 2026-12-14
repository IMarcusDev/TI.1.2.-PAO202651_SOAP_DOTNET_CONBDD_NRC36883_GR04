using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Respuesta de cotizarTransferencia (ECUD3, alterno 11). No se guarda nada. Si las cuentas
  /// tienen monedas distintas, Conversion es true y van la tasa, su fecha y el importe que se
  /// acreditará; si son iguales, Conversion es false e ImporteConvertido es el mismo importe.
  /// Los nombres de los campos son los de ConversionResponseDTO.
  /// </summary>
  public class CotizacionResponseDTO : ResponseDTO
  {
    public bool? Conversion { get; set; }
    public decimal? Importe { get; set; }
    public string? MonedaOrigen { get; set; }
    public string? MonedaDestino { get; set; }
    public decimal? Tasa { get; set; }
    public string? FechaTasa { get; set; }
    public decimal? ImporteConvertido { get; set; }
    public string? Proveedor { get; set; }

    // XmlSerializer (SOAP) solo escribe estos campos cuando tienen valor.
    public bool ShouldSerializeConversion() => Conversion != null;
    public bool ShouldSerializeImporte() => Importe != null;
    public bool ShouldSerializeTasa() => Tasa != null;
    public bool ShouldSerializeImporteConvertido() => ImporteConvertido != null;

    public static CotizacionResponseDTO Desde(MovimientoController.Cotizacion c)
    {
      CotizacionResponseDTO dto = new CotizacionResponseDTO
      {
        Estado = EstadosEnum.OK,
        Mensaje = MovimientoController.COTIZACION_OK,
        Conversion = c.ConConversion,
        Importe = c.Importe,
        MonedaOrigen = c.MonedaOrigen,
        MonedaDestino = c.MonedaDestino,
        ImporteConvertido = c.ImporteConvertido
      };
      if (c.Conversion != null)
      {
        dto.Tasa = c.Conversion.Tasa;
        dto.FechaTasa = ConversionResponseDTO.FechaTasaTexto(c.Conversion.FechaTasa);
        dto.Proveedor = c.Conversion.Proveedor;
      }
      return dto;
    }
  }
}
