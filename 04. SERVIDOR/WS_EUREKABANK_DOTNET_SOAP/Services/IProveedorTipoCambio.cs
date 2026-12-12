namespace WS_EUREKABANK_DOTNET_SOAP.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Tasa de USD a la moneda, con la fecha que informa el proveedor.</summary>
  public record TasaCambio(string Moneda, decimal Tasa, DateOnly Fecha, string Proveedor);

  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Fuente del tipo de cambio de USD a otra moneda (RQF-011, ECUD11). Es una interfaz para
  /// que las pruebas usen un proveedor falso y no dependan de Frankfurter.
  /// </summary>
  public interface IProveedorTipoCambio
  {
    public const string MONEDA_BASE = "USD";
    public const string PROVEEDOR = "Frankfurter";
    public const string TASA_NO_DISPONIBLE = "No fue posible obtener el tipo de cambio, intente más tarde";
    public const string MONEDA_NO_ADMITIDA = "Moneda no admitida";

    /// <summary>
    /// Tasa de USD a la moneda pedida. Si no hay una tasa válida lanza una excepción con
    /// TASA_NO_DISPONIBLE, o con MONEDA_NO_ADMITIDA si el proveedor no reconoce la moneda.
    /// </summary>
    TasaCambio ObtenerTasa(string moneda);
  }
}
