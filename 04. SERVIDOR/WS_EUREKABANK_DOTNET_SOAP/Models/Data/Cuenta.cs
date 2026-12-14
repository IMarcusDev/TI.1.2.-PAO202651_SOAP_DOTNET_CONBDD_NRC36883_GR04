namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  public class Cuenta
  {
    public string Id { get; set; } = "";
    public double Saldo { get; set; }
    //revisado y aprovado por Marcos Escobar
    public string Estado { get; set; } = "";

    // revisado y aprobado por Marcos Escobar
    // Moneda de la cuenta (CUENTAS.MONEDA_CUENTA): USD, EUR, JPY o RUB; sin valor es USD.
    private string moneda = Services.Monedas.USD;
    public string Moneda
    {
      get => Services.Monedas.DeCuenta(moneda);
      set => moneda = value;
    }
  }
}
