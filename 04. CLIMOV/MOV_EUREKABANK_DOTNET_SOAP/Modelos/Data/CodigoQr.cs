using System.Text.RegularExpressions;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Contenido de un QR de pago: EUREKABANK|PAY|&lt;uuid&gt; (la misma regla del servidor y del web). No lleva
/// cuentas ni saldos y no autoriza un pago por sí mismo: el servidor lo valida.
/// </summary>
public static partial class CodigoQr
{
    public const string FormatoInvalido = "El código QR no tiene un formato válido";

    [GeneratedRegex("^EUREKABANK\\|PAY\\|[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
    private static partial Regex Contenido();

    public static bool EsValido(string? contenido) => contenido is not null && Contenido().IsMatch(contenido.Trim());
}
