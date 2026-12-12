using System.Globalization;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Agencia completa, para la administración (solo empleado).</summary>
  public class AgenciaDTO
  {
    public int IdAgencia { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Ciudad { get; set; } = "";
    public string Provincia { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public string? Horario { get; set; }
    public string? Servicios { get; set; }
    public string EstadoAgencia { get; set; } = "";
    public string? EmpleadoRegistro { get; set; }
    public string FechaRegistro { get; set; } = "";

    public static AgenciaDTO Desde(Agencia a)
    {
      return new AgenciaDTO
      {
        IdAgencia = a.Id,
        Codigo = a.Codigo,
        Nombre = a.Nombre,
        Direccion = a.Direccion,
        Ciudad = a.Ciudad,
        Provincia = a.Provincia,
        Telefono = a.Telefono,
        Correo = a.Correo,
        Latitud = a.Latitud,
        Longitud = a.Longitud,
        Horario = a.Horario,
        Servicios = a.Servicios,
        EstadoAgencia = a.Estado,
        EmpleadoRegistro = a.EmpleadoRegistro,
        FechaRegistro = PagoDTO.FechaTexto(a.FechaRegistro)
      };
    }
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Agencia para el mapa público: sin estado ni datos internos.</summary>
  public class AgenciaPublicaDTO
  {
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Ciudad { get; set; } = "";
    public string Provincia { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string? Horario { get; set; }
    public string? Servicios { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }

    public static AgenciaPublicaDTO Desde(Agencia a)
    {
      return new AgenciaPublicaDTO
      {
        Codigo = a.Codigo,
        Nombre = a.Nombre,
        Direccion = a.Direccion,
        Ciudad = a.Ciudad,
        Provincia = a.Provincia,
        Telefono = a.Telefono,
        Correo = a.Correo,
        Horario = a.Horario,
        Servicios = a.Servicios,
        Latitud = a.Latitud,
        Longitud = a.Longitud
      };
    }
  }

  // revisado y aprobado por Marcos Escobar
  public class AgenciaResponseDTO : ResponseDTO
  {
    public AgenciaDTO? Agencia { get; set; }
  }

  // revisado y aprobado por Marcos Escobar
  public class ConsultaAgenciasResponseDTO : ResponseDTO
  {
    public List<AgenciaDTO> Agencias { get; set; } = new List<AgenciaDTO>();
  }

  // revisado y aprobado por Marcos Escobar
  public class ConsultaAgenciasPublicasResponseDTO : ResponseDTO
  {
    public List<AgenciaPublicaDTO> Agencias { get; set; } = new List<AgenciaPublicaDTO>();
  }
}
