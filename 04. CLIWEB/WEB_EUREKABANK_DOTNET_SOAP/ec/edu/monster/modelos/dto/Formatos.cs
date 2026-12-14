using System.Globalization;

namespace ec.edu.monster.modelos.dto;

/// <summary>
/// Display formats of the UI template: dates as dd/MM/yyyy HH:mm, amounts with the decimals and
/// the code of their currency (revisado y aprobado por Marcos Escobar: 1,250.50 USD, 30,000 JPY),
/// movement numbers with six digits.
/// </summary>
public static class Formatos
{
    // revisado y aprobado por Marcos Escobar: currency of the amounts that have no other
    private const string MonedaBase = "USD";

    private static readonly string[] FormatosIso =
        ["yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF"];

    /// <summary>Server date (ISO, e.g. 2026-11-03T09:15:00) as 03/11/2026 09:15; anything else unchanged.</summary>
    public static string Fecha(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso))
            return "";
        return DateTime.TryParseExact(iso.Trim(), FormatosIso, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fecha)
            ? fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
            : iso;
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Dollar amount, e.g. 1,250.50 USD (US style, 2 decimals); empty when missing.</summary>
    public static string Dinero(decimal? valor) => Dinero(valor, MonedaBase);

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Amount with the decimals and the code of its currency, e.g. 1,250.50 EUR or 30,000 JPY;
    /// without a currency only the number (2 decimals); empty when missing.
    /// </summary>
    public static string Dinero(decimal? valor, string? moneda)
    {
        if (valor is null)
            return "";
        string codigo = Codigo(moneda);
        return codigo.Length == 0 ? Monto(valor) : Monto(valor, codigo) + " " + codigo;
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Decimals of a currency: none in JPY, two in the others (also when it is unknown).</summary>
    public static int Decimales(string? moneda) => Codigo(moneda) == "JPY" ? 0 : 2;

    // revisado y aprobado por Marcos Escobar
    /// <summary>Currency code in upper case, or "" when missing.</summary>
    public static string Codigo(string? moneda) => moneda?.Trim().ToUpperInvariant() ?? "";

    /// <summary>Reference account of a movement, or "-" when it has none.</summary>
    public static string Referencia(string? cuenta)
        => string.IsNullOrWhiteSpace(cuenta) ? "-" : cuenta;

    /// <summary>Movement number with six digits, e.g. 000006; a value that is not a number stays as it is.</summary>
    public static string NumeroMovimiento(string? numero)
    {
        if (string.IsNullOrWhiteSpace(numero))
            return "";
        return int.TryParse(numero.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int valor)
            ? valor.ToString("D6", CultureInfo.InvariantCulture)
            : numero.Trim();
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Amount with two decimals and no currency sign, e.g. 1,250.50; empty when missing.</summary>
    public static string Monto(decimal? valor) => Monto(valor, MonedaBase);

    // revisado y aprobado por Marcos Escobar
    /// <summary>Amount with the decimals of its currency and no code, e.g. 1,250.50 or 30,000 (JPY).</summary>
    public static string Monto(decimal? valor, string? moneda)
    {
        if (valor is null)
            return "";
        // Half up, like the server
        int decimales = Decimales(moneda);
        decimal redondeado = Math.Round(valor.Value, decimales, MidpointRounding.AwayFromZero);
        return redondeado.ToString(decimales == 0 ? "#,##0" : "#,##0.00", CultureInfo.InvariantCulture);
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>Exchange rate as sent by the server, without trailing zeros, e.g. 0.92404; empty when missing.</summary>
    public static string Tasa(decimal? valor)
        => valor is null ? "" : valor.Value.ToString("0.############################", CultureInfo.InvariantCulture);

    // revisado y aprobado por Marcos Escobar
    /// <summary>Rate date (ISO, e.g. 2026-12-11) as 11/12/2026; anything else unchanged.</summary>
    public static string Dia(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso))
            return "";
        return DateTime.TryParseExact(iso.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dia)
            ? dia.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            : iso.Trim();
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Equivalent of a transfer with conversion, e.g. "18.48 EUR (tasa 0.92404 al 12/12/2026)";
    /// empty when the movement has no conversion.
    /// </summary>
    public static string Equivalente(decimal? importeConvertido, string? moneda, decimal? tasa, string? fechaTasa)
    {
        if (importeConvertido is null || string.IsNullOrWhiteSpace(moneda))
            return "";
        return $"{Dinero(importeConvertido, moneda)} (tasa {Tasa(tasa)} al {Dia(fechaTasa)})";
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Counterpart of a transfer between currencies (ECUD2, alternative flow 7), e.g.
    /// "Enviado 20.00 USD → recibido 17.25 EUR, tasa 0.8625 al 11/12/2026"; empty without conversion.
    /// </summary>
    public static string Contraparte(decimal? importeOrigen, string? monedaOrigen, decimal? importeConvertido,
        string? monedaDestino, decimal? tasa, string? fechaTasa)
    {
        if (importeOrigen is null || importeConvertido is null || Codigo(monedaOrigen).Length == 0
            || Codigo(monedaDestino).Length == 0)
            return "";
        return $"Enviado {Dinero(importeOrigen, monedaOrigen)} → recibido {Dinero(importeConvertido, monedaDestino)}, "
            + $"tasa {Tasa(tasa)} al {Dia(fechaTasa)}";
    }

    /// <summary>Decimal text from the server ("379.50"); null when missing or unreadable.</summary>
    public static decimal? Decimal(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;
        return decimal.TryParse(texto.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valor)
            ? valor
            : null;
    }
}
