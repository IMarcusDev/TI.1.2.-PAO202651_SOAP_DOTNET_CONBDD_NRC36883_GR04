using ec.edu.monster.filtros;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// GET /qr.png?contenido=EUREKABANK|PAY|&lt;uuid&gt; -> the merchant's payment QR as a PNG image
/// (employee-only). Only that format is drawn: anything else is a 400, so this route cannot be
/// used to render arbitrary content.
/// </summary>
[AuthFilter(SoloEmpleado = true)]
public class QrController : Controller
{
    [HttpGet("qr.png")]
    public IActionResult Png(string? contenido)
    {
        if (!CodigoQrService.EsContenidoValido(contenido))
            return BadRequest(CodigoQrService.FormatoInvalido);
        // The image of a code never changes; private: only this browser may keep it
        Response.Headers.CacheControl = "private, max-age=3600";
        return File(CodigoQrService.Png(contenido), "image/png");
    }
}
