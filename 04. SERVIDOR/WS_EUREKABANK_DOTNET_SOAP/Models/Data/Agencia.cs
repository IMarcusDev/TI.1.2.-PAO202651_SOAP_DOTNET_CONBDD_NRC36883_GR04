namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Agencia del banco (tabla AGENCIAS) que se muestra en el mapa. Estado es ACTIVA o
  /// INACTIVA; EmpleadoRegistro y FechaRegistro son datos internos que el mapa público no recibe.
  /// </summary>
  public record Agencia(
    int Id,
    string Codigo,
    string Nombre,
    string Direccion,
    string Ciudad,
    string Provincia,
    string? Telefono,
    string? Correo,
    decimal? Latitud,
    decimal? Longitud,
    string? Horario,
    string? Servicios,
    string Estado,
    string? EmpleadoRegistro,
    DateTime? FechaRegistro
  )
  {
    public const string ACTIVA = "ACTIVA";
    public const string INACTIVA = "INACTIVA";
  }
}
