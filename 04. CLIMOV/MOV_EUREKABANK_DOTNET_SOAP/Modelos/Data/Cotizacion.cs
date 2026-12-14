namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD3 FA11: cotización de una transferencia (cotizarTransferencia) antes de confirmarla. Con
/// cuentas de la misma moneda no hay conversión y el destino recibe el mismo importe; con monedas
/// distintas trae la tasa, su fecha y lo que recibirá el destino. No registra nada.
/// </summary>
/// <param name="MonedaOrigen">Moneda de la cuenta de origen: en ella se debita el importe.</param>
public sealed record Cotizacion(bool Conversion, decimal Importe, string MonedaOrigen, string MonedaDestino,
                                decimal? ImporteConvertido, decimal? Tasa, string FechaTasa)
{
    /// <summary>true si las cuentas tienen monedas distintas y el servidor convertirá el importe.</summary>
    public bool ConConversion => Conversion && ImporteConvertido is not null;

    /// <summary>Lo que recibirá el destino con la tasa y su fecha, o null si no hay conversión.</summary>
    public Equivalente? Acreditado() => ConConversion ? Equivalente.De(MonedaDestino, ImporteConvertido, Tasa, FechaTasa) : null;
}
