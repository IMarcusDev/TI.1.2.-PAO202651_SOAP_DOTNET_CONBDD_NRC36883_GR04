using System.Globalization;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Establecimiento completo, para la administración (solo empleado).</summary>
  public class EstablecimientoDTO
  {
    public int IdEstablecimiento { get; set; }
    public string Nombre { get; set; } = "";
    public string Ruc { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string CuentaReceptora { get; set; } = "";
    public string EstadoEstablecimiento { get; set; } = "";
    public string? EmpleadoRegistro { get; set; }
    public string FechaRegistro { get; set; } = "";
    public string ContenidoQr { get; set; } = "";

    public static EstablecimientoDTO Desde(Establecimiento e)
    {
      return new EstablecimientoDTO
      {
        IdEstablecimiento = e.Id,
        Nombre = e.Nombre,
        Ruc = e.Ruc,
        Direccion = e.Direccion,
        Telefono = e.Telefono,
        Correo = e.Correo,
        CuentaReceptora = e.CuentaReceptora,
        EstadoEstablecimiento = e.Estado,
        EmpleadoRegistro = e.EmpleadoRegistro,
        FechaRegistro = PagoDTO.FechaTexto(e.FechaRegistro),
        ContenidoQr = e.TokenQr == null ? "" : CodigoQrService.Contenido(e.TokenQr)
      };
    }
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Lo que ve quien paga: sin la cuenta receptora.</summary>
  public class ComercioDTO
  {
    public string Nombre { get; set; } = "";
    public string Ruc { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string ContenidoQr { get; set; } = "";

    public static ComercioDTO Desde(Establecimiento e)
    {
      return new ComercioDTO
      {
        Nombre = e.Nombre,
        Ruc = e.Ruc,
        Direccion = e.Direccion,
        ContenidoQr = CodigoQrService.Contenido(e.TokenQr ?? "")
      };
    }
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Comprobante de un pago QR (y de su anulación).</summary>
  public class PagoDTO
  {
    public string Referencia { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Comercio { get; set; } = "";
    public string Ruc { get; set; } = "";
    public string CuentaOrigen { get; set; } = "";
    public decimal Importe { get; set; }
    public string Moneda { get; set; } = "";
    public string EstadoPago { get; set; } = "";
    public int NumeroMovimiento { get; set; }
    public decimal? NuevoSaldo { get; set; }
    public string? AnuladoPor { get; set; }
    public string? MotivoAnulacion { get; set; }
    public string? FechaAnulacion { get; set; }

    public static PagoDTO Desde(Pago p)
    {
      return new PagoDTO
      {
        Referencia = p.Referencia,
        Fecha = FechaTexto(p.FechaPago),
        Comercio = p.Comercio,
        Ruc = p.Ruc,
        CuentaOrigen = p.CuentaOrigen,
        Importe = Math.Round(p.Importe, 2, MidpointRounding.AwayFromZero),
        Moneda = p.Moneda,
        EstadoPago = p.Estado,
        NumeroMovimiento = p.IdMovimiento,
        AnuladoPor = p.AnuladoPor,
        MotivoAnulacion = p.MotivoAnulacion,
        FechaAnulacion = p.FechaAnulacion == null ? null : FechaTexto(p.FechaAnulacion)
      };
    }

    /// <summary>Mismo formato de fecha que MovimientoDTO.</summary>
    public static string FechaTexto(DateTime? fecha)
    {
      return fecha?.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) ?? "";
    }
  }

  // revisado y aprobado por Marcos Escobar
  public class EstablecimientoResponseDTO : ResponseDTO
  {
    public EstablecimientoDTO? Establecimiento { get; set; }
  }

  // revisado y aprobado por Marcos Escobar
  public class ConsultaEstablecimientosResponseDTO : ResponseDTO
  {
    public List<EstablecimientoDTO> Establecimientos { get; set; } = new List<EstablecimientoDTO>();
  }

  // revisado y aprobado por Marcos Escobar
  public class ConsultaQrResponseDTO : ResponseDTO
  {
    public ComercioDTO? Comercio { get; set; }
  }

  // revisado y aprobado por Marcos Escobar
  public class PagoResponseDTO : ResponseDTO
  {
    public PagoDTO? Pago { get; set; }
  }

  // revisado y aprobado por Marcos Escobar
  public class HistorialPagosResponseDTO : ResponseDTO
  {
    public List<PagoDTO> Pagos { get; set; } = new List<PagoDTO>();
  }
}
