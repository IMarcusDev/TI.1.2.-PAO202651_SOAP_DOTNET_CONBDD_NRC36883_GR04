using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// "Administrar agencias" (ECUD9), employee-only:
/// GET  /admin-agencias         -> form and the list of every agency (with the one-time result)
/// POST /admin-agencias         -> registers the agency; Post/Redirect/Get on success
/// POST /admin-agencias/estado  -> activates or deactivates it (only ACTIVA ones are on the map)
/// </summary>
[Route("admin-agencias")]
[AuthFilter(SoloEmpleado = true)]
public class AdminAgenciasController(AgenciaService agenciaService) : ControladorBase
{
    /// <summary>Session flash key: {tipo: exito | error, mensaje}.</summary>
    public const string Flash = "resultadoAgencia";
    public const string IndiqueAgencia = "Indique la agencia";
    public const string EstadoInvalido = "El estado debe ser ACTIVA o INACTIVA";

    private const string Vista = "admin-agencias";

    [HttpGet("")]
    public async Task<IActionResult> Index()
        => await MostrarAsync(new AdminAgenciasVista { Resultado = TomarFlash(Flash) });

    [HttpPost("")]
    public async Task<IActionResult> Registrar(string? codigo, string? nombre, string? direccion, string? ciudad,
        string? provincia, string? telefono, string? correo, string? latitud, string? longitud, string? horario,
        string? servicios)
    {
        var form = new AgenciaForm(codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud,
            longitud, horario, servicios);
        var vista = new AdminAgenciasVista { Valores = form.Valores, Errores = form.Errores };
        if (!form.Valido)
            return await MostrarAsync(vista);

        ResultadoAgencia resultado = await agenciaService.RegistrarAgenciaAsync(Token, form.Codigo, form.Nombre,
            form.Direccion, form.Ciudad, form.Provincia, form.Telefono, form.Correo, form.Latitud!.Value,
            form.Longitud!.Value, form.Horario, form.Servicios);
        if (resultado.SesionExpirada)
            return SesionExpirada();
        if (!resultado.Ok)
            return await MostrarAsync(vista with { Error = resultado.Mensaje });

        // Post/Redirect/Get: a browser refresh never registers the agency twice
        GuardarFlash(Flash, Resultado("exito", resultado.Mensaje));
        return Redirect("~/admin-agencias");
    }

    [HttpGet("estado")]
    public IActionResult EstadoGet() => Redirect("~/admin-agencias");

    [HttpPost("estado")]
    public async Task<IActionResult> Estado(string? codigo, string? estado)
    {
        codigo = codigo?.Trim() ?? "";
        if (codigo.Length == 0)
        {
            GuardarFlash(Flash, Resultado("error", IndiqueAgencia));
        }
        else if (estado is not (Agencia.Activa_ or Agencia.Inactiva))
        {
            GuardarFlash(Flash, Resultado("error", EstadoInvalido));
        }
        else
        {
            ResultadoAgencia resultado = await agenciaService.CambiarEstadoAgenciaAsync(Token, codigo, estado);
            if (resultado.SesionExpirada)
                return SesionExpirada();
            GuardarFlash(Flash, Resultado(resultado.Ok ? "exito" : "error", resultado.Mensaje));
        }
        // Post/Redirect/Get: a browser refresh never repeats the change
        return Redirect("~/admin-agencias");
    }

    // The list below the form; its error does not hide a previous registration error
    private async Task<IActionResult> MostrarAsync(AdminAgenciasVista vista)
    {
        ListaAgencias lista = await agenciaService.ListarAgenciasAsync(Token);
        if (lista.SesionExpirada)
            return SesionExpirada();
        return View(Vista, lista.Ok ? vista with { Lista = lista } : vista with { Error = vista.Error ?? lista.Mensaje });
    }

    private static Dictionary<string, string> Resultado(string tipo, string mensaje)
        => new() { ["tipo"] = tipo, ["mensaje"] = mensaje };
}

// revisado y aprobado por Marcos Escobar
/// <summary>Data of the admin-agencias view.</summary>
public record AdminAgenciasVista
{
    public IReadOnlyDictionary<string, string> Valores { get; init; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<string, string> Errores { get; init; } = new Dictionary<string, string>();

    /// <summary>Server or connection message, shown as is.</summary>
    public string? Error { get; init; }

    /// <summary>One-time {tipo, mensaje} after a registration or a state change.</summary>
    public Dictionary<string, string>? Resultado { get; init; }

    /// <summary>Every agency; null when it could not be read.</summary>
    public ListaAgencias? Lista { get; init; }

    public string ValorDe(string campo) => Valores.TryGetValue(campo, out string? valor) ? valor : "";
    public string? ErrorDe(string campo) => Errores.TryGetValue(campo, out string? mensaje) ? mensaje : null;
    public bool ResultadoExito => Resultado?.GetValueOrDefault("tipo") == "exito";
}
