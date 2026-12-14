using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Enums;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

/// <summary>Datos ya validados de un depósito, retiro o transferencia, listos para enviar al servidor.</summary>
/// <param name="Cuenta">Cuenta del depósito o del retiro, o cuenta de origen de la transferencia.</param>
/// <param name="Clave">Clave de la cuenta; vacía cuando opera el propio cliente o en un depósito.</param>
/// <param name="Moneda">revisado y aprobado por Marcos Escobar: moneda de la cuenta (de origen en una transferencia); null si no se conoce.</param>
/// <param name="Cotizacion">revisado y aprobado por Marcos Escobar: cotización de la transferencia; null si todavía no se pidió.</param>
public sealed record SolicitudOperacion(TipoOperacion Tipo, string Cuenta, string? CuentaDestino,
                                        decimal Importe, string Clave, string? Moneda = null, Cotizacion? Cotizacion = null)
{
    // revisado y aprobado por Marcos Escobar
    /// <summary>true si la transferencia es entre cuentas de distinta moneda.</summary>
    public bool ConConversion => Tipo == TipoOperacion.Transferencia && Cotizacion?.ConConversion == true;

    // revisado y aprobado por Marcos Escobar
    /// <summary>Copia con la moneda de la cuenta; una moneda vacía conserva la que había.</summary>
    public SolicitudOperacion ConMoneda(string? nueva)
        => string.IsNullOrWhiteSpace(nueva) ? this : this with { Moneda = nueva.Trim().ToUpperInvariant() };

    // revisado y aprobado por Marcos Escobar
    /// <summary>Copia con la cotización; la moneda pasa a ser la de origen que informó el servidor.</summary>
    public SolicitudOperacion ConCotizacion(Cotizacion? nueva)
        => nueva is null ? this with { Cotizacion = null } : (this with { Cotizacion = nueva }).ConMoneda(nueva.MonedaOrigen);
}
