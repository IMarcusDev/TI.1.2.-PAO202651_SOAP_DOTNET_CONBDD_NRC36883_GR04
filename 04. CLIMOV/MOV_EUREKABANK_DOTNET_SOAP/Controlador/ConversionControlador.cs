using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Enums;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Servicios;

namespace MOV_EUREKABANK_DOTNET_SOAP.Controlador;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD10 Convertir moneda: equivalente de un monto elegido por el usuario, calculado por el servidor
/// (listarMonedas, convertirMonto). La tasa nunca se pide desde el teléfono y nada se guarda.
/// Cliente: la cuenta de su sesión; Empleado: cualquier cuenta.
/// </summary>
public class ConversionControlador(IConversionRepositorio repositorio, SesionServicio sesion) : ControladorConSesion(sesion)
{
    public const string MonedaVacia = "Seleccione la moneda de destino";

    /// <summary>Paso 2: monedas del servidor (no pide token).</summary>
    public Task<Resultado<IReadOnlyList<Moneda>>> MonedasAsync() => repositorio.ListarMonedasAsync();

    public bool PideCuenta => EsEmpleado;

    /// <summary>Paso 4: valida el formato en el orden del formulario (cuenta, importe, moneda).</summary>
    public ValidacionResultado Validar(string? cuentaIngresada, string? importeIngresado, string? monedaElegida)
    {
        if (PideCuenta)
        {
            string? error = ValidadorDatos.ErrorCuenta(ValidadorDatos.Limpiar(cuentaIngresada));
            if (error is not null)
                return ValidacionResultado.Error(Campo.Cuenta, error);
        }
        string? errorImporte = ValidadorDatos.ErrorImporte(ValidadorDatos.Limpiar(importeIngresado));
        if (errorImporte is not null)
            return ValidacionResultado.Error(Campo.Importe, errorImporte);
        if (CodigoMoneda(monedaElegida).Length == 0)
            return ValidacionResultado.Error(Campo.Moneda, MonedaVacia);
        return ValidacionResultado.Valida;
    }

    /// <summary>Pasos 5 a 8 en el servidor.</summary>
    public async Task<Resultado<Conversion>> ConvertirAsync(string? cuentaIngresada, string? importeIngresado, string? monedaElegida)
    {
        if (!HaySesion)
            return Resultado<Conversion>.Expirada(MensajeSesionExpirada);
        ValidacionResultado validacion = Validar(cuentaIngresada, importeIngresado, monedaElegida);
        if (!validacion.Valido)
            return Resultado<Conversion>.Error(validacion.Mensaje!);
        string cuenta = PideCuenta ? ValidadorDatos.Limpiar(cuentaIngresada) : CuentaSesion ?? "";
        return RevisarSesion(await repositorio.ConvertirMontoAsync(Token!, cuenta,
            ValidadorDatos.ConvertirImporte(importeIngresado)!.Value, CodigoMoneda(monedaElegida)));
    }

    /// <summary>Acepta el código solo o la etiqueta del selector («EUR (Euro)»): vale lo que va antes del paréntesis.</summary>
    public static string CodigoMoneda(string? monedaElegida)
    {
        string texto = monedaElegida ?? "";
        int parentesis = texto.IndexOf('(');
        return (parentesis < 0 ? texto : texto[..parentesis]).Trim().ToUpperInvariant();
    }
}
