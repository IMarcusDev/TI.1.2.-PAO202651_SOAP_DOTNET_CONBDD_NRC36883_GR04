using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

/// <summary>
/// Controller of the "Mis cuentas" screen (RF04/RF05). Read-only, GET only.
/// Only a Cliente has accounts of its own: an empleado gets a notice and no server call.
/// The account comes from the token on the server, never from the URL.
/// </summary>
[Route("cuentas")]
[AuthFilter]
public class CuentasController(CuentaService cuentaService) : ControladorBase
{
    private const string Vista = "cuentas";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (CuentaCliente is null)
            return View(Vista, new CuentasVista { SoloClientes = true });

        CuentaResultado resultado = await cuentaService.ConsultarCuentaAsync(Token);
        if (resultado.SesionExpirada)
            return SesionExpirada();

        return View(Vista, new CuentasVista
        {
            Error = resultado.Ok ? null : resultado.Mensaje,
            Cuenta = resultado.Ok ? resultado.Cuenta : null,
        });
    }
}
