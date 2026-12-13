namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>ECUD10: resultado de convertirMonto, calculado por el servidor. No registra nada.</summary>
public sealed record Conversion(string Cuenta, decimal Importe, string MonedaOrigen, string MonedaDestino,
                                decimal? Tasa, decimal? ImporteConvertido, string FechaTasa,
                                decimal? SaldoRestante, string Proveedor)
{
    public Equivalente? Equivalente() => Data.Equivalente.De(MonedaDestino, ImporteConvertido, Tasa, FechaTasa);
}
