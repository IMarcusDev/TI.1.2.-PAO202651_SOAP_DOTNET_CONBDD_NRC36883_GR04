namespace ec.edu.monster.modelos.dto;

/// <summary>
/// Answer of registrarDeposito / registrarRetiro / registrarTransferencia.
/// revisado y aprobado por Marcos Escobar: Equivalente is set by registrarTransferenciaConversion,
/// e.g. "18.48 EUR (tasa 0.92404 al 12/12/2026)", and empty otherwise.
/// </summary>
public record MovimientoResultado(
    bool Ok,
    string Mensaje,
    string NumeroMovimiento = "",
    decimal? NuevoSaldo = null,
    bool SesionExpirada = false,
    string Equivalente = "")
{
    public static MovimientoResultado Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, SesionExpirada: sesionExpirada);
}
