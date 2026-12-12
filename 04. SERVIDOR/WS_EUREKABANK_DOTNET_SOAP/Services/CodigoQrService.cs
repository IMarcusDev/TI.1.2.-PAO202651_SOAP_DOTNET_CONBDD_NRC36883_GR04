using System.Globalization;
using System.Text.RegularExpressions;

namespace WS_EUREKABANK_DOTNET_SOAP.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Contenido de los códigos QR de EurekaBank: EUREKABANK|PAY|UUID. Port del servidor Java.
  /// </summary>
  public static class CodigoQrService
  {
    public const string PREFIJO = "EUREKABANK|PAY|";
    public const string FORMATO_INVALIDO = "El código QR no tiene un formato válido";

    private static readonly Regex UUID_TEXTO = new Regex(
      "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$"
    );

    public static string Contenido(string token)
    {
      return PREFIJO + token;
    }

    /// <summary>Devuelve el UUID del contenido leído, en minúsculas.</summary>
    public static string ExtraerToken(string? contenido)
    {
      string texto = contenido?.Trim() ?? "";
      if (!texto.StartsWith(PREFIJO, StringComparison.Ordinal))
        throw new Exception(FORMATO_INVALIDO);

      string token = texto.Substring(PREFIJO.Length);
      if (!UUID_TEXTO.IsMatch(token))
        throw new Exception(FORMATO_INVALIDO);

      return token.ToLowerInvariant();
    }

    public static string NuevoToken()
    {
      return Guid.NewGuid().ToString();
    }

    /// <summary>Referencia única del pago: PQR-AAAAMMDD-número de movimiento con 8 cifras.</summary>
    public static string Referencia(DateTime fecha, int idMovimiento)
    {
      return "PQR-" + fecha.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + idMovimiento.ToString("D8");
    }
  }
}
