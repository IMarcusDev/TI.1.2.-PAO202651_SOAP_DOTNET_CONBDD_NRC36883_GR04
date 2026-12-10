namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  /// <summary>
  /// Solicitud de cobro creada por el empleado. El token identifica la solicitud, pero no
  /// autoriza el pago: el servidor valida la sesión, la vigencia, el estado y la cuenta.
  /// </summary>
  public class SolicitudPagoQR
  {
    public int Id { get; set; }
    public string Token { get; set; } = "";
    public int IdEstablecimiento { get; set; }
    public string Comercio { get; set; } = "";
    public bool EstablecimientoActivo { get; set; }
    public string CuentaReceptora { get; set; } = "";
    public decimal Importe { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaExpiracion { get; set; }
    public string Estado { get; set; } = "";
    // Calculada en SQL Server (GETDATE) para no depender de la zona horaria del servidor de aplicaciones
    public bool Vigente { get; set; }
  }
}
