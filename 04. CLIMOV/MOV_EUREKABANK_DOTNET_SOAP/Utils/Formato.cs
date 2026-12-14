using System.Globalization;
using System.Text.RegularExpressions;

namespace MOV_EUREKABANK_DOTNET_SOAP.Utils;

/// <summary>
/// RNF-009: importes con la moneda de la cuenta (dos decimales; ninguno en JPY); fechas con el
/// formato dd/MM/yyyy HH:mm.
/// </summary>
public static partial class Formato
{
    public const string SinDato = "—";
    // revisado y aprobado por Marcos Escobar
    public const string MonedaBase = "USD";
    // revisado y aprobado por Marcos Escobar
    public const string MonedaSinDecimales = "JPY";

    private static readonly NumberFormatInfo Simbolos = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NegativeSign = "-",
    };

    [GeneratedRegex(@"^([0-9]{4})-([0-9]{2})-([0-9]{2})(?:[T ]([0-9]{2}):([0-9]{2}))?.*$")]
    private static partial Regex FechaIso();

    public static string Importe(decimal? valor) => Monto(valor, null);

    // revisado y aprobado por Marcos Escobar: el número va con los decimales de la moneda
    public static string Importe(decimal? valor, string? moneda)
    {
        string texto = Monto(valor, moneda);
        string codigo = Codigo(moneda);
        return valor is null || codigo.Length == 0 ? texto : $"{texto} {codigo}";
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Solo el número, con los decimales de la moneda: 1.250,50 o, en JPY, 30.000.</summary>
    public static string Monto(decimal? valor, string? moneda)
    {
        if (valor is not decimal v)
            return SinDato;
        int decimales = Decimales(moneda);
        return Math.Round(v, decimales, MidpointRounding.AwayFromZero).ToString(decimales == 0 ? "#,##0" : "#,##0.00", Simbolos);
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Decimales de una moneda: ninguno en JPY, dos en las demás (también si no se conoce).</summary>
    public static int Decimales(string? moneda) => Codigo(moneda) == MonedaSinDecimales ? 0 : 2;

    // revisado y aprobado por Marcos Escobar
    /// <summary>Código de la moneda en mayúsculas, o vacío si no llegó.</summary>
    public static string Codigo(string? moneda) => moneda?.Trim().ToUpperInvariant() ?? "";

    /// <summary>Muestra la fecha del servidor con el formato del ERS; si no la reconoce, la deja como llegó.</summary>
    public static string Fecha(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return SinDato;

        Match iso = FechaIso().Match(texto.Trim());
        if (!iso.Success)
            return texto.Trim();

        string fecha = $"{iso.Groups[3].Value}/{iso.Groups[2].Value}/{iso.Groups[1].Value}";
        return iso.Groups[4].Success ? $"{fecha} {iso.Groups[4].Value}:{iso.Groups[5].Value}" : fecha;
    }

    public static string Fecha(DateTime fecha) => fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    // revisado y aprobado por Marcos Escobar
    /// <summary>Tasa de cambio sin ceros a la derecha: «0,92404».</summary>
    public static string Tasa(decimal? valor)
        => valor is decimal v ? v.ToString("0.############################", CultureInfo.InvariantCulture).Replace('.', ',') : SinDato;

    // revisado y aprobado por Marcos Escobar
    /// <summary>ECUD2 FA7 y ECUD3 FA11: «18,48 EUR (tasa 0,92404 al 12/12/2026)»; vacío si no hay equivalente.</summary>
    public static string Equivalente(Modelos.Data.Equivalente? equivalente)
    {
        if (equivalente is null)
            return "";
        string texto = Importe(equivalente.Importe, equivalente.Moneda);
        return equivalente.Tasa is null ? texto : $"{texto} (tasa {TasaYFecha(equivalente)})";
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// ECUD2 FA7: contraparte de una transferencia entre cuentas de distinta moneda, por ejemplo
    /// «Enviado 20,00 USD → recibido 17,25 EUR, tasa 0,8625 al 11/12/2026»; vacío si no hubo conversión.
    /// </summary>
    public static string Contraparte(Modelos.Data.Movimiento? movimiento)
    {
        Modelos.Data.Equivalente? recibido = movimiento?.Equivalente;
        if (recibido is null || movimiento!.ImporteOrigen is null || Codigo(movimiento.MonedaOrigen).Length == 0)
            return "";
        string texto = $"Enviado {Importe(movimiento.ImporteOrigen, movimiento.MonedaOrigen)} → recibido {Importe(recibido.Importe, recibido.Moneda)}";
        return recibido.Tasa is null ? texto : $"{texto}, tasa {TasaYFecha(recibido)}";
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>«0,8625 al 11/12/2026»: la tasa aplicada y su fecha (sin fecha si no llegó).</summary>
    public static string TasaYFecha(Modelos.Data.Equivalente? equivalente)
    {
        if (equivalente?.Tasa is null)
            return SinDato;
        string fecha = string.IsNullOrEmpty(equivalente.FechaTasa) ? "" : " al " + Fecha(equivalente.FechaTasa);
        return Tasa(equivalente.Tasa) + fecha;
    }
}
