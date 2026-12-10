using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

/// <summary>
/// Controller of the "Mis cuentas" screen (RF04/RF05/RF12). Read-only, GET only.
/// Only a Cliente has accounts of its own: an empleado gets a notice and no server call.
/// The account comes from the token on the server, never from the URL.
/// The EUR equivalent is informative: it never changes the balance.
/// </summary>
[Route("cuentas")]
[AuthFilter]
public class CuentasController(CuentaService cuentaService, IProveedorDivisas divisas) : ControladorBase
{
    private const string Vista = "cuentas";
    private const string Euro = "EUR";
    public const string AvisoSinCotizacion = "No se pudo consultar la cotización de divisas. Su saldo no se modifica.";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (CuentaCliente is null)
            return View(Vista, new CuentasVista { SoloClientes = true });

        CuentaResultado resultado = await cuentaService.ConsultarCuentaAsync(Token);
        if (resultado.SesionExpirada)
            return SesionExpirada();

        if (!resultado.Ok)
            return View(Vista, new CuentasVista { Error = resultado.Mensaje });

        var (equivalente, aviso) = await EquivalenteEnEurosAsync(resultado.Cuenta!);
        return View(Vista, new CuentasVista
        {
            Cuenta = resultado.Cuenta,
            Equivalente = equivalente,
            AvisoDivisa = aviso,
        });
    }

    private async Task<(string? Equivalente, string? Aviso)> EquivalenteEnEurosAsync(CuentaConsultada cuenta)
    {
        if (cuenta.Saldo is not decimal saldo || cuenta.Moneda == Euro)
            return (null, null);

        decimal? tasa = await divisas.TasaAsync(cuenta.Moneda, Euro);
        if (tasa is null)
            return (null, AvisoSinCotizacion);

        decimal monto = Math.Round(saldo * tasa.Value, 2, MidpointRounding.AwayFromZero);
        return (CuentasVista.FormatearEuros(monto), null);
    }
}
