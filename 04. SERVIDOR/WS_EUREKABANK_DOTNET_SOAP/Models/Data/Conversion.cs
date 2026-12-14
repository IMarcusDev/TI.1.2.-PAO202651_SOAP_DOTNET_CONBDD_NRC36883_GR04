namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Conversión entre dos monedas (tabla CONVERSIONES). Al convertir solo se calcula; en una
  /// transferencia entre cuentas de distinta moneda se guarda con el número del movimiento.
  /// revisado y aprobado por Marcos Escobar: ImporteOrigen va en la moneda de origen y
  /// ImporteConvertido en la de destino.
  /// </summary>
  public class Conversion
  {
    public int IdMovimiento { get; set; }
    public string MonedaOrigen { get; set; } = "USD";
    public string MonedaDestino { get; set; } = "";
    public decimal Tasa { get; set; }
    public decimal ImporteOrigen { get; set; }
    public decimal ImporteConvertido { get; set; }
    public DateOnly FechaTasa { get; set; }
    public string Proveedor { get; set; } = "Frankfurter";
  }
}
