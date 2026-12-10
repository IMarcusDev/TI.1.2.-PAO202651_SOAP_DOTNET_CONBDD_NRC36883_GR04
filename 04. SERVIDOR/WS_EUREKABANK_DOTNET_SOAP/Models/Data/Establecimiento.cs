namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  /// <summary>Comercio que cobra con QR (Parte Práctica Dos). Su cuenta receptora recibe el pago.</summary>
  public class Establecimiento
  {
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; }
    public string CuentaReceptora { get; set; } = "";
  }
}
