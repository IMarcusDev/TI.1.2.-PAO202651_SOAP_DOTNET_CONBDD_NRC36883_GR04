using QRCoder;

namespace ec.edu.monster.modelos.servicios;

/// <summary>
/// Makes the QR image on the server (QRCoder), so the payment link never goes to a third-party site.
/// SVG output: QRCoder's PNG writer needs System.Drawing.Common, a second package this project does not need.
/// The image is returned as an SVG data URI to put straight in an img tag.
/// </summary>
public static class GeneradorQr
{
    public static string SvgDataUri(string texto)
    {
        using var generador = new QRCodeGenerator();
        using QRCodeData datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M);
        string svg = new SvgQRCode(datos).GetGraphic(8);
        return "data:image/svg+xml;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(svg));
    }
}
