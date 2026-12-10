namespace ec.edu.monster.modelos.dto;

/// <summary>
/// Answer of "Mis cuentas": the account of the logged-in Cliente, already formatted for the view.
/// Built by CuentaService from the SOAP response of consultarCuentas.
/// </summary>
public record CuentaResultado(bool Ok, string Mensaje, CuentaConsultada? Cuenta, bool SesionExpirada = false)
{
    public static CuentaResultado Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, null, sesionExpirada);
}
