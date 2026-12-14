namespace ec.edu.monster.modelos.dto;

/// <summary>
/// Answer of registrarDeposito / registrarRetiro / registrarTransferencia.
/// revisado y aprobado por Marcos Escobar: a transfer between accounts of different currencies
/// (Fase 6) also carries the currency of the source account (MonedaOrigen), the credited amount
/// already formatted (Acreditado, e.g. "17.25 EUR") and the rate with its date (Tasa, e.g.
/// "0.8625 al 11/12/2026"); without conversion the three are empty.
/// </summary>
public record MovimientoResultado(
    bool Ok,
    string Mensaje,
    string NumeroMovimiento = "",
    decimal? NuevoSaldo = null,
    bool SesionExpirada = false,
    string MonedaOrigen = "",
    string Acreditado = "",
    string Tasa = "")
{
    public static MovimientoResultado Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, SesionExpirada: sesionExpirada);

    // revisado y aprobado por Marcos Escobar
    /// <summary>True when the server converted between the currencies of both accounts.</summary>
    public bool Conversion => Acreditado.Length > 0;
}
