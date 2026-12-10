using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

/// <summary>
/// Controller of the "Agencias" screen (RF09/RF10). Read-only, GET only, for any logged-in user.
/// </summary>
[Route("agencias")]
[AuthFilter]
public class AgenciasController(AgenciaService agenciaService) : ControladorBase
{
    private const string Vista = "agencias";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        AgenciasResultado resultado = await agenciaService.ConsultarAgenciasAsync(Token);
        if (resultado.SesionExpirada)
            return SesionExpirada();

        return View(Vista, new AgenciasVista
        {
            Error = resultado.Ok ? null : resultado.Mensaje,
            Agencias = resultado.Agencias,
        });
    }

    /// <summary>
    /// The agencies as JSON for any HTTP client (workshop test plan, "Consultar agencias | Devuelve JSON").
    /// 200: array of { id, nombre, direccion, latitud, longitud }. 401: session expired. 502: the SOAP server failed.
    /// </summary>
    [HttpGet("json")]
    public async Task<IActionResult> ComoJson()
    {
        AgenciasResultado resultado = await agenciaService.ConsultarAgenciasAsync(Token);
        if (resultado.SesionExpirada)
        {
            HttpContext.Session.Clear();
            return StatusCode(StatusCodes.Status401Unauthorized, new { mensaje = resultado.Mensaje });
        }
        if (!resultado.Ok)
            return StatusCode(StatusCodes.Status502BadGateway, new { mensaje = resultado.Mensaje });

        return Json(resultado.Agencias.Select(a => new { a.Id, a.Nombre, a.Direccion, a.Latitud, a.Longitud }));
    }
}
