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
}
