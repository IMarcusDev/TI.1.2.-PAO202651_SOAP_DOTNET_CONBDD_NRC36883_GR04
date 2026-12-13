using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Electronic receipt of a QR payment (ECUD13): GET /comprobante?referencia=PQR-...
/// Both roles; the server only returns a Cliente's own payments. Read-only, printable.
/// Right after paying, the message and the new balance of that payment are shown once: the new
/// balance only comes in the payment answer.
/// </summary>
[Route("comprobante")]
[AuthFilter]
public class ComprobanteController(PagoQrService pagoQrService) : ControladorBase
{
    public const string ReferenciaVacia = "Indique la referencia del pago";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? referencia)
    {
        referencia = referencia?.Trim() ?? "";
        var vista = new ComprobanteVista();

        // Only the flash of the payment being shown
        if (TomarFlash(PagoQrController.Flash) is { } flash && flash.GetValueOrDefault("referencia") == referencia)
            vista = vista with { Exito = flash.GetValueOrDefault("mensaje"), NuevoSaldo = flash.GetValueOrDefault("nuevoSaldo") };

        if (referencia.Length == 0)
            return View("comprobante", vista with { Error = ReferenciaVacia });

        ResultadoPago resultado = await pagoQrService.ConsultarPagoAsync(Token, referencia);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        return View("comprobante", resultado.Ok && resultado.Pago is not null
            ? vista with { Pago = resultado.Pago }
            : vista with { Error = resultado.Mensaje });
    }
}

// revisado y aprobado por Marcos Escobar
public record ComprobanteVista
{
    public Pago? Pago { get; init; }
    public string? Exito { get; init; }
    public string? NuevoSaldo { get; init; }
    public string? Error { get; init; }
}
