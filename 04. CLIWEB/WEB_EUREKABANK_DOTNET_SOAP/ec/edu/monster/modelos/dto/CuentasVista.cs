namespace ec.edu.monster.modelos.dto;

/// <summary>Model of the "Mis cuentas" view.</summary>
public class CuentasVista
{
    public bool SoloClientes { get; init; }
    public string? Error { get; init; }
    public CuentaConsultada? Cuenta { get; init; }
}
