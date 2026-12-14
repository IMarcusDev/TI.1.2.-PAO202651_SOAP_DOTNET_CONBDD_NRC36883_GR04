namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  /// <summary>Datos de la cuenta que devuelve consultarMovimientos.</summary>
  //revisado y aprovado por Marcos Escobar
  public class CuentaDTO
  {
    public string NumeroCuenta { get; set; } = "";
    public string Titular { get; set; } = "";
    // revisado y aprobado por Marcos Escobar: la moneda de la cuenta (CUENTAS.MONEDA_CUENTA).
    public string Moneda { get; set; } = "USD";
    public decimal Saldo { get; set; }
    public string EstadoCuenta { get; set; } = "";
  }
}
