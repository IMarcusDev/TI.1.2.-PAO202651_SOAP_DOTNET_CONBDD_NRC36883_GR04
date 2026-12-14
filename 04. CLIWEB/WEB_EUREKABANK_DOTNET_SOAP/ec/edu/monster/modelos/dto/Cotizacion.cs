namespace ec.edu.monster.modelos.dto;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Answer of cotizarTransferencia (ECUD3, alternative flow 11): what the destination account will
/// receive before confirming. Nothing is stored. Between currencies Conversion is true and the
/// rate, its date and the credited amount are set; with the same currency Conversion is false and
/// ImporteConvertido is the same amount.
/// </summary>
public record Cotizacion(
    bool Ok,
    string Mensaje,
    bool Conversion = false,
    decimal? Importe = null,
    string MonedaOrigen = "",
    string MonedaDestino = "",
    decimal? Tasa = null,
    string FechaTasa = "",
    decimal? ImporteConvertido = null,
    bool SesionExpirada = false)
{
    /// <summary>Failed quote (server error, expired session or connection problem).</summary>
    public static Cotizacion Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, SesionExpirada: sesionExpirada);

    /// <summary>Debited amount, e.g. 20.00 USD.</summary>
    public string ImporteFormateado => Formatos.Dinero(Importe, MonedaOrigen);

    /// <summary>Credited amount, e.g. 17.25 EUR or 3,240 JPY.</summary>
    public string ImporteConvertidoFormateado => Formatos.Dinero(ImporteConvertido, MonedaDestino);

    public string TasaFormateada => Formatos.Tasa(Tasa);

    /// <summary>Rate date as dd/MM/yyyy.</summary>
    public string FechaTasaFormateada => Formatos.Dia(FechaTasa);
}
