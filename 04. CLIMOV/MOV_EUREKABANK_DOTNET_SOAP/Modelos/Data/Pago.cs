namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Pago con QR. El estado lo decide el servidor; el móvil solo lo muestra.</summary>
public sealed record Pago(string Referencia, string Fecha, string Comercio, string Ruc, string CuentaOrigen,
                          decimal? Importe, string Moneda, string Estado, string NumeroMovimiento, decimal? NuevoSaldo)
{
    public const string EstadoPagado = "PAGADO";
    public const string EstadoAnulado = "ANULADO";

    public bool EstaAnulado => string.Equals(Estado, EstadoAnulado, StringComparison.OrdinalIgnoreCase);
}
