using QRCoder;

namespace ec.edu.monster.modelos.servicios;

/// <summary>
/// Makes the QR image on the server (QRCoder), so the payment link never goes to a third-party site.
/// The image is returned as a PNG data URI to put straight in an img tag.
/// </summary>
public static class GeneradorQr
{
    public static string PngDataUri(string texto)
    {
        using var generador = new QRCodeGenerator();
        using QRCodeData datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M);
        byte[] png = new PngByteQRCode(datos).GetGraphic(8);
        return "data:image/png;base64," + Convert.ToBase64String(png);
    }
}
