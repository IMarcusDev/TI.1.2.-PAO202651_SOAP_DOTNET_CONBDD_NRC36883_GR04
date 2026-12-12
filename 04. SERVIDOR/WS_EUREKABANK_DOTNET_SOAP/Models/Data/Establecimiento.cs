namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Comercio que recibe pagos con QR (tabla ESTABLECIMIENTOS). La cuenta receptora es una
  /// cuenta existente y nunca se envía a quien paga. TokenQr es el token del QR activo
  /// del establecimiento (null si no se consultó o no tiene).
  /// </summary>
  public record Establecimiento(
    int Id,
    string Nombre,
    string Ruc,
    string Direccion,
    string? Telefono,
    string? Correo,
    string CuentaReceptora,
    string Estado,
    string? EmpleadoRegistro,
    DateTime? FechaRegistro,
    string? TokenQr
  );
}
