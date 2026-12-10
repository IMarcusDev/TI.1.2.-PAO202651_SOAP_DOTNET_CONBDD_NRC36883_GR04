using System.Globalization;

namespace ec.edu.monster.modelos.dto;

/// <summary>Model of the "Mis cuentas" view.</summary>
public class CuentasVista
{
    public bool SoloClientes { get; init; }
    public string? Error { get; init; }
    public CuentaConsultada? Cuenta { get; init; }

    /// <summary>Informative equivalent of the balance in EUR, e.g. "€ 459.56". Null when not shown.</summary>
    public string? Equivalente { get; init; }

    /// <summary>Message when the rate could not be fetched. The balance is still shown.</summary>
    public string? AvisoDivisa { get; init; }

    public static string FormatearEuros(decimal monto)
        => "€ " + monto.ToString("0.00", CultureInfo.InvariantCulture);
}
