namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  // Pagos QR (Parte Práctica Dos). Operaciones nuevas: no cambian ningún DTO existente.

  public class EstablecimientosResponseDTO : ResponseDTO
  {
    public List<EstablecimientoDTO> Establecimientos { get; set; } = new List<EstablecimientoDTO>();
  }

  public class EstablecimientoDTO
  {
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; }
  }

  public class SolicitudQRResponseDTO : ResponseDTO
  {
    public string Token { get; set; } = "";
    public int IdEstablecimiento { get; set; }
    public string Comercio { get; set; } = "";
    public decimal Importe { get; set; }
    public DateTime FechaExpiracion { get; set; }
    public string EstadoSolicitud { get; set; } = "";
    public bool Vigente { get; set; }
  }

  public class PagoQRResponseDTO : ResponseDTO
  {
    public int IdPago { get; set; }
    public string Referencia { get; set; } = "";
    public string Comercio { get; set; } = "";
    public decimal Importe { get; set; }
    public string CuentaOrigen { get; set; } = "";
    public DateTime FechaPago { get; set; }
    public decimal NuevoSaldo { get; set; }
  }

  public class ConsultaPagosQRResponseDTO : ResponseDTO
  {
    public List<PagoQRDTO> Pagos { get; set; } = new List<PagoQRDTO>();
  }

  public class PagoQRDTO
  {
    public int IdPago { get; set; }
    public string Referencia { get; set; } = "";
    public string Comercio { get; set; } = "";
    public string CuentaOrigen { get; set; } = "";
    public decimal Importe { get; set; }
    public DateTime FechaPago { get; set; }
    public string Estado { get; set; } = "";
  }
}
