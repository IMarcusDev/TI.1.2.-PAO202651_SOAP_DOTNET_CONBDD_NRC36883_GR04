namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Equivalente informativo de una transferencia con conversión: moneda, importe, tasa y fecha de la tasa.</summary>
public sealed record Equivalente(string Moneda, decimal Importe, decimal? Tasa, string FechaTasa)
{
    /// <summary>null si falta la moneda o el importe (transferencia en dólares).</summary>
    public static Equivalente? De(string? moneda, decimal? importe, decimal? tasa, string? fechaTasa)
        => string.IsNullOrWhiteSpace(moneda) || importe is null
            ? null
            : new Equivalente(moneda.Trim(), importe.Value, tasa, fechaTasa?.Trim() ?? "");
}
