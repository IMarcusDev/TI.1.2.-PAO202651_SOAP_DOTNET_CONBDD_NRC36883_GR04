namespace ec.edu.monster.modelos.dto;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Answer of convertirMonto (ECUD10): the equivalent of the amount the user chose, calculated by
/// the server with the rate of its provider. Informative only: nothing is stored and no balance
/// changes. FechaTasa is the ISO date of the rate.
/// </summary>
public record Conversion(
    decimal? Importe,
    string MonedaOrigen,
    string MonedaDestino,
    decimal? Tasa,
    decimal? ImporteConvertido,
    string FechaTasa,
    decimal? SaldoRestante,
    string Proveedor)
{
    /// <summary>Amount as a plain number, e.g. 20.00, for the "Transferir este monto" link.</summary>
    public string ImportePlano => Importe?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) ?? "";

    public string TasaFormateada => Formatos.Tasa(Tasa);

    // revisado y aprobado por Marcos Escobar: with the decimals of the target currency (JPY none)
    public string ImporteConvertidoFormateado => Formatos.Monto(ImporteConvertido, MonedaDestino);

    // revisado y aprobado por Marcos Escobar
    /// <summary>Amount with the code of the account currency, e.g. 20.00 EUR.</summary>
    public string ImporteFormateado => Formatos.Dinero(Importe, MonedaOrigen);

    /// <summary>Rate date as dd/MM/yyyy.</summary>
    public string FechaTasaFormateada => Formatos.Dia(FechaTasa);

    // revisado y aprobado por Marcos Escobar: the balance is in the currency of the account
    public string SaldoRestanteFormateado => Formatos.Dinero(SaldoRestante, MonedaOrigen);

    // revisado y aprobado por Marcos Escobar: the source is the currency of the account
    /// <summary>ECUD10 step 9, e.g. "20.00 EUR = 3,240 JPY (tasa 162 al 12/12/2026). Valor referencial."</summary>
    public string Resumen => $"{Formatos.Dinero(Importe, MonedaOrigen)} = "
        + $"{Formatos.Equivalente(ImporteConvertido, MonedaDestino, Tasa, FechaTasa)}. Valor referencial.";
}

// revisado y aprobado por Marcos Escobar
/// <summary>Answer of convertirMonto: the conversion, or the server message when it failed.</summary>
public record ResultadoConversion(bool Ok, string Mensaje, Conversion? Conversion = null, bool SesionExpirada = false)
{
    public static ResultadoConversion Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, null, sesionExpirada);
}

// revisado y aprobado por Marcos Escobar
/// <summary>One currency admitted by the server, e.g. EUR / Euro.</summary>
public record Moneda(string Codigo, string Nombre)
{
    /// <summary>Selector label: the code with the name in parentheses, e.g. "EUR (Euro)".</summary>
    public string Etiqueta => string.IsNullOrWhiteSpace(Nombre) ? Codigo : $"{Codigo} ({Nombre})";
}

// revisado y aprobado por Marcos Escobar
/// <summary>Answer of listarMonedas: the currencies the server admits, in its order.</summary>
public record ListaMonedas(bool Ok, string Mensaje, IReadOnlyList<Moneda> Monedas)
{
    public static ListaMonedas Error(string mensaje) => new(false, mensaje, []);

    /// <summary>True when the code is one of the listed currencies.</summary>
    public bool Contiene(string codigo) => Monedas.Any(m => m.Codigo == codigo);
}
