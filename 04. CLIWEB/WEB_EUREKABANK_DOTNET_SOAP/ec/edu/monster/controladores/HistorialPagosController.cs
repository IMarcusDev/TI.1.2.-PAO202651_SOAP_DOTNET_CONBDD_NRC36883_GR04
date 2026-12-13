using ec.edu.monster.filtros;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.AspNetCore.Mvc;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// "Historial de pagos" (QR payments, newest first) and the reversal (ECUD14/15).
/// GET  /historial-pagos           -> Cliente: always the session account (the parameter is ignored);
///                                    Empleado: ?cuenta=X for one account, blank = the most recent payments
/// POST /anular-pago               -> Empleado: reverses a PAGADO payment with a required reason and
///                                    goes back to the same account with a one-time result
/// </summary>
[AuthFilter]
public class HistorialPagosController(PagoQrService pagoQrService) : ControladorBase
{
    /// <summary>Session flash key: {tipo: exito | error, mensaje, referencia}.</summary>
    public const string Flash = "resultadoAnulacion";
    public const int MaxMotivo = 200;
    public const string ReferenciaVacia = "Indique la referencia del pago";
    public const string MotivoVacio = "Ingrese el motivo de la anulación";
    public const string MotivoLargo = "El motivo debe tener como máximo 200 caracteres";

    [HttpGet("historial-pagos")]
    public async Task<IActionResult> Index(string? cuenta)
    {
        Dictionary<string, string>? resultado = TomarFlash(Flash);
        // A Cliente can only see their own payments: the parameter is ignored
        cuenta = (CuentaCliente ?? cuenta)?.Trim() ?? "";
        HistorialPagos historial = await pagoQrService.HistorialPagosAsync(Token, cuenta);
        if (historial.SesionExpirada)
            return SesionExpirada();
        return View("historial-pagos", new HistorialPagosVista
        {
            Cuenta = cuenta,
            EsEmpleado = SesionUsuario.EsEmpleado(HttpContext.Session),
            Resultado = resultado,
            Historial = historial.Ok ? historial : null,
            Error = historial.Ok ? null : historial.Mensaje,
        });
    }

    [HttpGet("anular-pago")]
    public IActionResult AnularGet() => Redirect("~/historial-pagos");

    [HttpPost("anular-pago")]
    [AuthFilter(SoloEmpleado = true)]
    public async Task<IActionResult> Anular(string? referencia, string? motivo, string? cuenta)
    {
        referencia = referencia?.Trim() ?? "";
        motivo = motivo?.Trim() ?? "";
        cuenta = cuenta?.Trim() ?? "";
        string? error = referencia.Length == 0 ? ReferenciaVacia
            : motivo.Length == 0 ? MotivoVacio
            : motivo.Length > MaxMotivo ? MotivoLargo
            : null;
        if (error is not null)
        {
            GuardarFlash(Flash, Resultado("error", error, referencia));
        }
        else
        {
            ResultadoPago resultado = await pagoQrService.AnularPagoAsync(Token, referencia, motivo);
            if (resultado.SesionExpirada)
                return SesionExpirada();
            GuardarFlash(Flash, Resultado(resultado.Ok ? "exito" : "error", resultado.Mensaje, referencia));
        }
        // Back to the same account the employee was looking at
        return Redirect(cuenta.Length == 0 ? "~/historial-pagos" : "~/historial-pagos?cuenta=" + Uri.EscapeDataString(cuenta));
    }

    private static Dictionary<string, string> Resultado(string tipo, string mensaje, string referencia)
        => new() { ["tipo"] = tipo, ["mensaje"] = mensaje, ["referencia"] = referencia };
}

// revisado y aprobado por Marcos Escobar
public record HistorialPagosVista
{
    public string Cuenta { get; init; } = "";
    public bool EsEmpleado { get; init; }
    public Dictionary<string, string>? Resultado { get; init; }
    public HistorialPagos? Historial { get; init; }
    public string? Error { get; init; }

    public bool ResultadoExito => Resultado?.GetValueOrDefault("tipo") == "exito";
}
