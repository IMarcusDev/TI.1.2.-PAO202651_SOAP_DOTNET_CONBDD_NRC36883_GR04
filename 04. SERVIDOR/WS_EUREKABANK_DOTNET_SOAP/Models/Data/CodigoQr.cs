namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Código QR estático de un establecimiento (tabla CODIGOS_QR). El token es un UUID que
  /// por sí solo no autoriza ningún pago. FechaExpiracion null = no expira.
  /// </summary>
  public record CodigoQr(
    int Id,
    int IdEstablecimiento,
    string Token,
    string Estado,
    DateTime FechaCreacion,
    DateTime? FechaExpiracion
  );
}
