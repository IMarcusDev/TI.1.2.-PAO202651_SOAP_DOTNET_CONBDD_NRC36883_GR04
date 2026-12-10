namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  /// <summary>Pago confirmado de una solicitud QR. El débito y el crédito quedan en MOVIMIENTOS.</summary>
  public class PagoQR
  {
    public int Id { get; set; }
    public Guid Referencia { get; set; }
    public int IdSolicitud { get; set; }
    public string Comercio { get; set; } = "";
    public string CuentaOrigen { get; set; } = "";
    public string CuentaDestino { get; set; } = "";
    public decimal Importe { get; set; }
    public DateTime FechaPago { get; set; }
    public string Estado { get; set; } = "";
  }
}
