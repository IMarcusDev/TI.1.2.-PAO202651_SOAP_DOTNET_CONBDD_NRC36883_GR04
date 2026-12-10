namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  /// <summary>Agencia de EurekaBank con su ubicación (RF09 del taller mashup).</summary>
  public class Agencia
  {
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
  }
}
