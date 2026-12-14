namespace WS_EUREKABANK_DOTNET_SOAP.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Monedas de EurekaBank (mantenimiento multimoneda). Una cuenta está en USD, EUR, JPY o RUB
  /// (CUENTAS.MONEDA_CUENTA); se puede convertir a cualquiera de las admitidas. El yen no
  /// tiene decimales y las demás tienen dos.
  /// </summary>
  public static class Monedas
  {
    public const string USD = "USD";
    public const string JPY = "JPY";

    /// <summary>Monedas en que puede estar una cuenta (CK_MONEDA_CUENTA).</summary>
    public static readonly IReadOnlyList<string> DE_CUENTA = new List<string> { "USD", "EUR", "JPY", "RUB" };

    /// <summary>Monedas admitidas (ISO 4217) con su nombre, en el orden en que se muestran.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> ADMITIDAS = new List<KeyValuePair<string, string>>
    {
      new("USD", "Dólar estadounidense"),
      new("EUR", "Euro"),
      new("GBP", "Libra esterlina"),
      new("JPY", "Yen japonés"),
      new("CAD", "Dólar canadiense"),
      new("MXN", "Peso mexicano"),
      new("BRL", "Real brasileño"),
      new("CHF", "Franco suizo"),
      new("CNY", "Yuan chino"),
      new("RUB", "Rublo ruso")
    };

    public static string Normalizar(string? codigo)
    {
      return (codigo ?? "").Trim().ToUpperInvariant();
    }

    /// <summary>Decimales de la moneda: 0 en JPY, 2 en las demás.</summary>
    public static int Decimales(string? codigo)
    {
      return Normalizar(codigo) == JPY ? 0 : 2;
    }

    /// <summary>Redondea mitad hacia arriba a los decimales de la moneda.</summary>
    public static decimal Redondear(decimal valor, string? codigo)
    {
      return Math.Round(valor, Decimales(codigo), MidpointRounding.AwayFromZero);
    }

    /// <summary>True si el importe tiene más decimales de los que admite la moneda (JPY con decimales).</summary>
    public static bool ExcedeDecimales(decimal importe, string? codigo)
    {
      return decimal.Round(importe, Decimales(codigo)) != importe;
    }

    /// <summary>Moneda de una cuenta: sin valor es USD (columna con DEFAULT 'USD').</summary>
    public static string DeCuenta(string? codigo)
    {
      string normalizado = Normalizar(codigo);
      return normalizado.Length == 0 ? USD : normalizado;
    }
  }
}
