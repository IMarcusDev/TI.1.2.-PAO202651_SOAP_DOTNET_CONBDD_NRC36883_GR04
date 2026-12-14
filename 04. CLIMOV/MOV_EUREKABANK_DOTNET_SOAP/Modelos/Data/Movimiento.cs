namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar: Equivalente de una transferencia con conversión (ECUD2, alterno 7)
// e importe y moneda de origen (lo enviado); Importe viene en la moneda de la cuenta consultada
public sealed record Movimiento(string Numero, string Fecha, string Tipo, string Accion,
                                decimal? Importe, string CuentaReferencia, Equivalente? Equivalente = null,
                                decimal? ImporteOrigen = null, string MonedaOrigen = "")
{
    public const string AccionIngreso = "INGRESO";
    public const string AccionSalida = "SALIDA";

    public bool EsIngreso => string.Equals(Accion?.Trim(), AccionIngreso, StringComparison.OrdinalIgnoreCase);

    public bool TieneReferencia => !string.IsNullOrWhiteSpace(CuentaReferencia);
}
