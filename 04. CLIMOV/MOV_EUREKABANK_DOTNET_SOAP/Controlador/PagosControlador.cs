using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Servicios;

namespace MOV_EUREKABANK_DOTNET_SOAP.Controlador;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Historial de pagos con QR y comprobantes. El cliente ve los pagos de su cuenta; el empleado, los de la
/// cuenta que escriba. La anulación (ECUD15) es solo del web.
/// </summary>
public class PagosControlador(IPagoQrRepositorio repositorio, SesionServicio sesion) : ControladorConSesion(sesion)
{
    public bool PideCuenta => EsEmpleado;

    public string? ErrorCuenta(string? cuentaIngresada)
        => PideCuenta ? ValidadorDatos.ErrorCuenta(ValidadorDatos.Limpiar(cuentaIngresada)) : null;

    public async Task<Resultado<IReadOnlyList<Pago>>> HistorialAsync(string? cuentaIngresada)
    {
        if (!HaySesion)
            return Resultado<IReadOnlyList<Pago>>.Expirada(MensajeSesionExpirada);
        string? error = ErrorCuenta(cuentaIngresada);
        if (error is not null)
            return Resultado<IReadOnlyList<Pago>>.Error(error);
        string cuenta = PideCuenta ? ValidadorDatos.Limpiar(cuentaIngresada) : CuentaSesion ?? "";
        return RevisarSesion(await repositorio.HistorialPagosAsync(Token!, cuenta));
    }
}
