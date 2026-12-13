using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// "Establecimientos" (ECUD12), employee-only: the merchants that receive QR payments, each one
/// with its QR image (/qr.png).
/// GET  /establecimientos -> registration form + list of merchants
/// POST /establecimientos -> validates, registers and redirects (Post/Redirect/Get) with a one-time message
/// </summary>
[Route("establecimientos")]
[AuthFilter(SoloEmpleado = true)]
public class EstablecimientosController(PagoQrService pagoQrService) : ControladorBase
{
    public const string Flash = "mensajeEstablecimiento";

    private const string Vista = "establecimientos";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        string? exito = HttpContext.Session.GetString(Flash);
        HttpContext.Session.Remove(Flash);
        return await MostrarAsync(new EstablecimientosVista { Exito = exito });
    }

    [HttpPost("")]
    public async Task<IActionResult> Registrar(string? nombre, string? ruc, string? direccion, string? telefono,
        string? correo, string? cuentaReceptora)
    {
        var form = new EstablecimientoForm(nombre, ruc, direccion, telefono, correo, cuentaReceptora);
        var vista = new EstablecimientosVista { Valores = form.Valores, Errores = form.Errores };
        if (!form.Valido)
            return await MostrarAsync(vista);

        RegistroEstablecimiento resultado = await pagoQrService.RegistrarEstablecimientoAsync(Token, form.Nombre,
            form.Ruc, form.Direccion, form.Telefono, form.Correo, form.CuentaReceptora);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        if (!resultado.Ok)
            return await MostrarAsync(vista with { Error = resultado.Mensaje });

        // Post/Redirect/Get: a browser refresh never registers the merchant twice
        HttpContext.Session.SetString(Flash, resultado.Mensaje);
        return Redirect("~/establecimientos");
    }

    // The list below the form; its error does not hide a previous registration error
    private async Task<IActionResult> MostrarAsync(EstablecimientosVista vista)
    {
        ListaEstablecimientos lista = await pagoQrService.ListarEstablecimientosAsync(Token);
        if (lista.SesionExpirada)
            return SesionExpirada();
        return View(Vista, lista.Ok ? vista with { Lista = lista } : vista with { Error = vista.Error ?? lista.Mensaje });
    }
}

// revisado y aprobado por Marcos Escobar
public record EstablecimientosVista
{
    public IReadOnlyDictionary<string, string> Valores { get; init; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<string, string> Errores { get; init; } = new Dictionary<string, string>();
    public string? Exito { get; init; }
    public string? Error { get; init; }
    public ListaEstablecimientos? Lista { get; init; }

    public string ValorDe(string campo) => Valores.TryGetValue(campo, out string? valor) ? valor : "";
    public string? ErrorDe(string campo) => Errores.TryGetValue(campo, out string? mensaje) ? mensaje : null;
}
