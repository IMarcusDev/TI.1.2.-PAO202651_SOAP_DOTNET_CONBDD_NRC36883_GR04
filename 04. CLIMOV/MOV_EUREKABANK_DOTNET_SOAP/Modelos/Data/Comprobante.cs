namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

/// <param name="NuevoSaldo">Nuevo saldo de la cuenta, o de la cuenta de origen en una transferencia.</param>
/// <param name="Equivalente">revisado y aprobado por Marcos Escobar: equivalente de una transferencia con conversión.</param>
public sealed record Comprobante(SolicitudOperacion Solicitud, string NumeroMovimiento, decimal? NuevoSaldo, DateTime Fecha,
                                 Equivalente? Equivalente = null)
{
    // revisado y aprobado por Marcos Escobar
    /// <summary>Moneda de la cuenta (de origen): la del importe debitado y la del nuevo saldo.</summary>
    public string? Moneda => Solicitud.Moneda;
}
