using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// "Agencias" (ECUD7) and "Cómo llegar" (ECUD8). The map is public (no AuthFilter):
/// GET /agencias            -> agencias (normal layout) with a session, agencias-publico without one
/// GET /api/agencias        -> JSON of the ACTIVA agencies with valid coordinates, read by js/agencias.js
/// The user's location stays in the browser: it goes only to OSRM, never to this server.
/// </summary>
public class AgenciasController(AgenciaService agenciaService) : Controller
{
    public const string ErrorPublico = "No se pudieron consultar las agencias";

    [HttpGet("agencias")]
    public IActionResult Index()
    {
        Response.Headers.CacheControl = "no-store";
        bool conSesion = SesionUsuario.TokenDe(HttpContext.Session) is not null;
        return View(conSesion ? "agencias" : "agencias-publico");
    }

    [HttpGet("api/agencias")]
    public async Task<IActionResult> Api([FromServices] ILogger<AgenciasController> log)
    {
        Response.Headers.CacheControl = "no-store";
        ListaAgencias lista = await agenciaService.ListarAgenciasActivasAsync();
        if (!lista.Ok)
        {
            // Public endpoint: the real cause (it may hold the SOAP server address) only goes to the log
            log.LogWarning("No se pudieron consultar las agencias: {Mensaje}", lista.Mensaje);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ErrorPublico });
        }

        var agencias = new List<object>();
        foreach (Agencia a in lista.Agencias)
        {
            // MAP12: the server already filters them; a bad one is skipped and only its code is logged
            if (!a.TieneCoordenadasValidas())
            {
                log.LogWarning("Agencia {Codigo} excluida del mapa: coordenadas inválidas", a.Codigo);
                continue;
            }
            agencias.Add(new
            {
                codigo = a.Codigo,
                nombre = a.Nombre,
                direccion = a.Direccion,
                ciudad = a.Ciudad,
                provincia = a.Provincia,
                telefono = Nulo(a.Telefono),
                correo = Nulo(a.Correo),
                horario = Nulo(a.Horario),
                servicios = Nulo(a.Servicios),
                latitud = a.LatitudNumero,
                longitud = a.LongitudNumero,
            });
        }
        return Json(agencias);
    }

    // Missing text is JSON null, never ""
    private static string? Nulo(string valor) => valor.Length == 0 ? null : valor;
}
