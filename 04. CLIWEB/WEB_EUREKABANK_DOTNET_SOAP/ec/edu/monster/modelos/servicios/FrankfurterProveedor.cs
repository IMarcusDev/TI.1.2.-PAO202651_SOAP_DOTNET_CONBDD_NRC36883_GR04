using System.Text.Json;
using System.Text.RegularExpressions;

namespace ec.edu.monster.modelos.servicios;

/// <summary>
/// Frankfurter API (https://frankfurter.dev): tasas de cambio de referencia del BCE (RF12).
/// Llamada desde el servidor de la web, no desde el navegador. Nunca lanza: cualquier fallo es "sin cotización".
/// </summary>
public class FrankfurterProveedor(HttpClient cliente) : IProveedorDivisas
{
    public const string UrlBase = "https://api.frankfurter.dev/v1/";
    public static readonly TimeSpan TiempoEspera = TimeSpan.FromSeconds(8);

    private static readonly Regex Codigo = new("^[A-Z]{3}$", RegexOptions.CultureInvariant);

    public async Task<decimal?> TasaAsync(string desde, string hacia)
    {
        // Solo códigos ISO de tres letras: nada que modifique la URL
        if (!Codigo.IsMatch(desde) || !Codigo.IsMatch(hacia))
            return null;

        try
        {
            using HttpResponseMessage respuesta = await cliente.GetAsync($"latest?base={desde}&symbols={hacia}");
            if (!respuesta.IsSuccessStatusCode)
                return null;

            using JsonDocument documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            if (documento.RootElement.TryGetProperty("rates", out JsonElement tasas)
                && tasas.TryGetProperty(hacia, out JsonElement valor)
                && valor.TryGetDecimal(out decimal tasa)
                && tasa > 0)
            {
                return tasa;
            }
            return null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }
}
