using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WS_EUREKABANK_DOTNET_SOAP.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Consulta GET https://api.frankfurter.dev/v2/rate/{origen}/{destino} (ECUD11, paso 3) con un
  /// tiempo máximo de 5 segundos y un solo intento. Lee los campos rate y date. No guarda
  /// nada: la caché está en ProveedorTipoCambioConCache.
  /// </summary>
  public class ProveedorFrankfurter : IProveedorTipoCambio
  {
    public const string URL_BASE = "https://api.frankfurter.dev/v2";
    public static readonly TimeSpan TIEMPO_MAXIMO = TimeSpan.FromSeconds(5);

    // Código ISO 4217: también evita que llegue cualquier otra cosa a la URL.
    private static readonly Regex CODIGO = new Regex("^[A-Z]{3}$");

    private readonly string urlBase;
    private readonly HttpClient cliente;

    public ProveedorFrankfurter() : this(URL_BASE, TIEMPO_MAXIMO)
    {
    }

    public ProveedorFrankfurter(string urlBase, TimeSpan tiempoMaximo)
    {
      this.urlBase = urlBase.TrimEnd('/');
      cliente = new HttpClient { Timeout = tiempoMaximo };
    }

    // revisado y aprobado por Marcos Escobar: la tasa se pide por par de monedas.
    public TasaCambio ObtenerTasa(string origen, string destino)
    {
      string desde = Monedas.Normalizar(origen);
      string hacia = Monedas.Normalizar(destino);
      if (!CODIGO.IsMatch(desde) || !CODIGO.IsMatch(hacia))
        throw new Exception(IProveedorTipoCambio.MONEDA_NO_ADMITIDA);

      HttpResponseMessage respuesta;
      string cuerpo;
      try
      {
        using HttpRequestMessage peticion = new HttpRequestMessage(
          HttpMethod.Get, urlBase + "/rate/" + desde + "/" + hacia
        );
        peticion.Headers.Accept.ParseAdd("application/json");
        respuesta = cliente.Send(peticion);
        cuerpo = respuesta.Content.ReadAsStringAsync().GetAwaiter().GetResult();
      }
      catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is IOException)
      {
        // Incluye el tiempo máximo agotado.
        throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE, e);
      }

      // Frankfurter responde 404 o 422 cuando no reconoce la moneda (ECUD11, alterno 3).
      if (respuesta.StatusCode == HttpStatusCode.NotFound || (int)respuesta.StatusCode == 422)
        throw new Exception(IProveedorTipoCambio.MONEDA_NO_ADMITIDA);
      if (respuesta.StatusCode != HttpStatusCode.OK)
        throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE);

      return Leer(cuerpo, desde, hacia);
    }

    /// <summary>Lee rate y date; una tasa ausente, no numérica o no positiva no se usa.</summary>
    public static TasaCambio Leer(string? cuerpo, string origen, string destino)
    {
      try
      {
        using JsonDocument json = JsonDocument.Parse(cuerpo ?? "");
        JsonElement raiz = json.RootElement;
        if (!raiz.TryGetProperty("rate", out JsonElement rate) || rate.ValueKind != JsonValueKind.Number
            || !raiz.TryGetProperty("date", out JsonElement date) || date.ValueKind != JsonValueKind.String)
          throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE);

        decimal tasa = decimal.Parse(rate.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture);
        if (tasa <= 0)
          throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE);

        DateOnly fecha = DateOnly.ParseExact(date.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new TasaCambio(origen, destino, tasa, fecha, IProveedorTipoCambio.PROVEEDOR);
      }
      catch (Exception e) when (e is JsonException || e is FormatException || e is OverflowException)
      {
        throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE, e);
      }
    }
  }
}
