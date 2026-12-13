using System.Text.RegularExpressions;
using QRCoder;

namespace ec.edu.monster.modelos.servicios;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Payment QR codes on the client side: checks the content format and draws the PNG image with
/// QRCoder (on this server: the content never goes to a third-party site). The content is
/// EUREKABANK|PAY|&lt;uuid&gt; (same rule as the server): it never carries an account, a balance or
/// personal data, and it does not authorize a payment by itself.
/// </summary>
public static partial class CodigoQrService
{
    public const string FormatoInvalido = "El código QR no tiene un formato válido";

    // 8 pixels per module: about 300 px for a payment code, easy to scan from a screen
    private const int PixelesPorModulo = 8;

    /// <summary>True when the (trimmed) content has the EUREKABANK|PAY|&lt;uuid&gt; format.</summary>
    public static bool EsContenidoValido(string? contenido)
        => contenido is not null && Contenido().IsMatch(contenido.Trim());

    /// <summary>PNG image of the (trimmed) content; ArgumentException when the format is wrong.</summary>
    public static byte[] Png(string? contenido)
    {
        if (!EsContenidoValido(contenido))
            throw new ArgumentException(FormatoInvalido, nameof(contenido));
        // Medium error correction and the standard 4-module quiet zone
        using var generador = new QRCodeGenerator();
        using QRCodeData datos = generador.CreateQrCode(contenido!.Trim(), QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(datos).GetGraphic(PixelesPorModulo);
    }

    [GeneratedRegex("^EUREKABANK\\|PAY\\|[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
    private static partial Regex Contenido();
}
