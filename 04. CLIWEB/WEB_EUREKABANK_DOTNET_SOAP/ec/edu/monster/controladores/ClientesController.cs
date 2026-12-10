using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

/// <summary>
/// Controller of the "Clientes" screens (RF02/RF03). Only for the Empleado: a Cliente gets a notice
/// and the server is never called. The password is only read on POST and never sent back to the view.
/// GET  /clientes         -> list
/// GET  /clientes/nuevo   -> register form
/// POST /clientes/nuevo   -> validates, calls the SOAP service and redirects (PRG)
/// </summary>
[Route("clientes")]
[AuthFilter]
public class ClientesController(ClienteService clienteService) : ControladorBase
{
    public const string SoloEmpleados = "Esta pantalla es solo para empleados.";

    private const string Vista = "clientes";
    private const string VistaNuevo = "clienteNuevo";
    private const string Flash = "comprobanteCliente";

    private bool EsEmpleado => SesionUsuario.EsEmpleado(HttpContext.Session);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (!EsEmpleado)
            return View(Vista, new ClientesVista { SoloEmpleados = true });

        string? mensaje = TomarFlash(Flash)?.GetValueOrDefault("mensaje");
        ClientesResultado resultado = await clienteService.ConsultarClientesAsync(Token);
        if (resultado.SesionExpirada)
            return SesionExpirada();

        return View(Vista, new ClientesVista
        {
            Mensaje = mensaje,
            Error = resultado.Ok ? null : resultado.Mensaje,
            Clientes = resultado.Ok ? resultado.Clientes : [],
        });
    }

    [HttpGet("nuevo")]
    public IActionResult Nuevo()
    {
        if (!EsEmpleado)
            return View(Vista, new ClientesVista { SoloEmpleados = true });
        return View(VistaNuevo, new ClienteNuevoVista());
    }

    [HttpPost("nuevo")]
    public async Task<IActionResult> Registrar(string? cuenta, string? usuario, string? clave, string? nombre,
        string? apellido, string? direccion, string? dni)
    {
        if (!EsEmpleado)
            return View(Vista, new ClientesVista { SoloEmpleados = true });

        var datos = new NuevoClienteForm(
            Cuenta: (cuenta ?? "").Trim(),
            Usuario: (usuario ?? "").Trim(),
            Clave: clave ?? "",
            Nombre: (nombre ?? "").Trim(),
            Apellido: (apellido ?? "").Trim(),
            Direccion: (direccion ?? "").Trim(),
            Dni: (dni ?? "").Trim());

        // Validated here too: hidden or edited fields can be tampered with
        IReadOnlyDictionary<string, string> errores = datos.Validar();
        if (errores.Count > 0)
            return Formulario(datos, errores);

        RegistroClienteResultado resultado = await clienteService.RegistrarClienteAsync(Token, datos);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        if (!resultado.Ok)
            return Formulario(datos, error: resultado.Mensaje);

        GuardarFlash(Flash, new Dictionary<string, string>
        {
            ["mensaje"] = $"Cliente registrado. Número de cuenta: {resultado.NumeroCuenta}",
        });

        // Post/Redirect/Get: a browser refresh never registers the client twice
        return Redirect("~/clientes");
    }

    // Keeps what the user typed, except the password: it is never rendered back
    private ViewResult Formulario(NuevoClienteForm datos, IReadOnlyDictionary<string, string>? errores = null, string? error = null)
        => View(VistaNuevo, new ClienteNuevoVista
        {
            Form = datos with { Clave = "" },
            Errores = errores ?? new Dictionary<string, string>(),
            Error = error,
        });
}
