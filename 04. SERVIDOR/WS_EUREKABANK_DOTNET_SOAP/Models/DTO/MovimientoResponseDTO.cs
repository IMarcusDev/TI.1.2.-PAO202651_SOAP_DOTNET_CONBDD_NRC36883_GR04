namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  public class MovimientoResponseDTO : ResponseDTO
  {
    public int IdMovimiento { get; set; }
    //revisado y aprovado por Marcos Escobar
    public int NumeroMovimiento { get; set; }
    //revisado y aprovado por Marcos Escobar
    public decimal? NuevoSaldo { get; set; }
    // revisado y aprobado por Marcos Escobar
    // Solo en registrarTransferenciaConversion. Si son nulos no se envían en SOAP, para que las
    // respuestas de siempre no cambien.
    public string? MonedaDestino { get; set; }
    public decimal? Tasa { get; set; }
    public decimal? ImporteConvertido { get; set; }
    public string? FechaTasa { get; set; }

    // revisado y aprobado por Marcos Escobar
    // XmlSerializer (SOAP) solo escribe estos campos cuando tienen valor.
    public bool ShouldSerializeTasa() => Tasa != null;
    public bool ShouldSerializeImporteConvertido() => ImporteConvertido != null;
  }
}
