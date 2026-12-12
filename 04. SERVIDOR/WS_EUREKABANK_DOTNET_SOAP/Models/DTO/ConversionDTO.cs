using System.Globalization;
using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  // revisado y aprobado por Marcos Escobar
  public class MonedaDTO
  {
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Respuesta de listarMonedas.</summary>
  public class ConsultaMonedasResponseDTO : ResponseDTO
  {
    public List<MonedaDTO> Monedas { get; set; } = new List<MonedaDTO>();
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Respuesta de convertirMonto (ECUD10): el cálculo, sin registrar nada.</summary>
  public class ConversionResponseDTO : ResponseDTO
  {
    public decimal? Importe { get; set; }
    public string? MonedaOrigen { get; set; }
    public string? MonedaDestino { get; set; }
    public decimal? Tasa { get; set; }
    public decimal? ImporteConvertido { get; set; }
    public string? FechaTasa { get; set; }
    public decimal? SaldoRestante { get; set; }
    public string? Proveedor { get; set; }

    public static ConversionResponseDTO Desde(ConversionController.Resultado r)
    {
      return new ConversionResponseDTO
      {
        Estado = EstadosEnum.OK,
        Mensaje = ConversionController.CONVERSION_OK,
        Importe = r.Conversion.ImporteOrigen,
        MonedaOrigen = r.Conversion.MonedaOrigen,
        MonedaDestino = r.Conversion.MonedaDestino,
        Tasa = r.Conversion.Tasa,
        ImporteConvertido = r.Conversion.ImporteConvertido,
        FechaTasa = FechaTasaTexto(r.Conversion.FechaTasa),
        SaldoRestante = r.SaldoRestante,
        Proveedor = r.Conversion.Proveedor
      };
    }

    /// <summary>Fecha de la tasa en ISO (AAAA-MM-DD).</summary>
    public static string FechaTasaTexto(DateOnly fecha)
    {
      return fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
  }
}
