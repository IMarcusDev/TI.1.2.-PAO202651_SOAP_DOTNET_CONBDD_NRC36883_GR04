using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  /// <summary>Respuesta de consultarAgencias: la lista de agencias con su ubicación.</summary>
  public class ConsultaAgenciasResponseDTO : ResponseDTO
  {
    public List<AgenciaDTO> Agencias { get; set; } = new List<AgenciaDTO>();
  }

  public class AgenciaDTO
  {
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }

    public static AgenciaDTO FromAgencia(Agencia a) => new AgenciaDTO
    {
      Id = a.Id,
      Nombre = a.Nombre,
      Direccion = a.Direccion,
      Latitud = a.Latitud,
      Longitud = a.Longitud
    };
  }
}
