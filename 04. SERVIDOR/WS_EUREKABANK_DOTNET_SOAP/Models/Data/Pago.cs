namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Pago con QR (tabla PAGOS) con el nombre y RUC del comercio y su cuenta receptora
  /// (esta última solo se usa en el servidor, no se envía en los comprobantes).
  /// </summary>
  public record Pago(
    int Id,
    string Referencia,
    string CuentaOrigen,
    int IdEstablecimiento,
    string Comercio,
    string Ruc,
    string CuentaReceptora,
    int IdQr,
    decimal Importe,
    string Moneda,
    string Estado,
    string ClaveIdempotencia,
    int IdMovimiento,
    DateTime? FechaPago,
    string? AnuladoPor,
    string? MotivoAnulacion,
    DateTime? FechaAnulacion,
    int? IdMovimientoAnulacion
  )
  {
    public const string PAGADO = "PAGADO";
    public const string ANULADO = "ANULADO";
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Resultado de pagar o anular: el pago, el saldo de la cuenta del cliente después de la
  /// operación y si la respuesta repite un pago ya registrado con la misma clave de
  /// idempotencia (en ese caso no se volvió a debitar).
  /// </summary>
  public record PagoRealizado(Pago Pago, double NuevoSaldo, bool Repetido);
}
