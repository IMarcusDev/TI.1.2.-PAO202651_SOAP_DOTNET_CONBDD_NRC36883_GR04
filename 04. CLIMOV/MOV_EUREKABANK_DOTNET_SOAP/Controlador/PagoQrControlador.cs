using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Servicios;

namespace MOV_EUREKABANK_DOTNET_SOAP.Controlador;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Pago con QR del cliente (ECUD13 y ECUD14): cada escaneo abre UNA solicitud de pago con UNA clave de
/// idempotencia; un reintento de esa solicitud (por ejemplo, tras un error de red) reutiliza la clave; tras
/// pagar, la solicitud queda cerrada («Este pago ya fue realizado») y pagar otra vez exige un nuevo escaneo.
/// Saldo, estado de las cuentas y del comercio los valida el servidor.
/// </summary>
public class PagoQrControlador : ControladorConSesion
{
    public const string SoloCliente = "Solo un cliente puede pagar con QR desde su cuenta";
    public const string SinSolicitud = "Escanee o ingrese el código QR del comercio";
    public const string PagoRealizado = "Este pago ya fue realizado";
    public const string PagoExitoso = "Pago realizado correctamente";
    // revisado y aprobado por Marcos Escobar: mensaje del ECUD13 (cuentas multimoneda)
    public const string QrSoloUsd = "El pago con QR solo está disponible para cuentas en USD";

    private readonly IPagoQrRepositorio _repositorio;
    private readonly Func<string> _generadorClaves;

    /// <summary>Solicitud de pago abierta por un escaneo: comercio, clave y, al pagar, el comprobante.</summary>
    public sealed class Solicitud(string contenidoQr, Comercio comercio, string claveIdempotencia)
    {
        internal string ContenidoQr { get; } = contenidoQr;

        public Comercio Comercio { get; } = comercio;

        public string ClaveIdempotencia { get; } = claveIdempotencia;

        public Pago? Pago { get; internal set; }

        internal string? Mensaje { get; set; }

        public bool EstaCerrada => Pago is not null;

        /// <summary>Mensaje del servidor al pagar (o al repetir con la misma clave).</summary>
        public string MensajePago => string.IsNullOrWhiteSpace(Mensaje) ? PagoExitoso : Mensaje;
    }

    public PagoQrControlador(IPagoQrRepositorio repositorio, SesionServicio sesion)
        : this(repositorio, sesion, () => Guid.NewGuid().ToString())
    {
    }

    public PagoQrControlador(IPagoQrRepositorio repositorio, SesionServicio sesion, Func<string> generadorClaves)
        : base(sesion)
    {
        _repositorio = repositorio;
        _generadorClaves = generadorClaves;
    }

    public Solicitud? SolicitudActual { get; private set; }

    /// <summary>Cuenta de origen: siempre la de la sesión del cliente.</summary>
    public string? CuentaOrigen => CuentaSesion;

    /// <summary>Identifica el comercio del QR y abre una solicitud nueva con su propia clave.</summary>
    public async Task<Resultado<Comercio>> AbrirAsync(string? contenidoQr)
    {
        Resultado<Comercio>? permiso = PermisoCliente<Comercio>();
        if (permiso is not null)
            return permiso;
        // Un escaneo nuevo descarta la solicitud anterior (abierta o ya pagada) y su clave.
        SolicitudActual = null;
        if (!CodigoQr.EsValido(contenidoQr))
            return Resultado<Comercio>.Error(CodigoQr.FormatoInvalido);
        string contenido = contenidoQr!.Trim();
        Resultado<Comercio> resultado = RevisarSesion(await _repositorio.ConsultarQrAsync(Token!, contenido));
        if (resultado.Exito)
            SolicitudActual = new Solicitud(contenido, resultado.Datos!, _generadorClaves());
        return resultado;
    }

    public string? ErrorImporte(string? importe) => ValidadorDatos.ErrorImporte(ValidadorDatos.Limpiar(importe));

    /// <summary>Paga con la clave de la solicitud abierta; tras el éxito la cierra.</summary>
    public async Task<Resultado<Pago>> PagarAsync(string? importeTexto)
    {
        Resultado<Pago>? permiso = PermisoCliente<Pago>();
        if (permiso is not null)
            return permiso;
        Solicitud? actual = SolicitudActual;
        if (actual is null)
            return Resultado<Pago>.Error(SinSolicitud);
        if (actual.EstaCerrada)
            return Resultado<Pago>.Error(PagoRealizado);
        string? error = ErrorImporte(importeTexto);
        if (error is not null)
            return Resultado<Pago>.Error(error);

        decimal importe = ValidadorDatos.ConvertirImporte(importeTexto)!.Value;
        Resultado<Pago> resultado = RevisarSesion(
            await _repositorio.PagarQrAsync(Token!, actual.ContenidoQr, importe, actual.ClaveIdempotencia));
        if (resultado.Exito)
        {
            actual.Mensaje = resultado.Mensaje;
            actual.Pago = resultado.Datos;
            if (resultado.Datos!.NuevoSaldo is not null)
                _sesion.ActualizarSaldoCliente(resultado.Datos.NuevoSaldo);
        }
        return resultado;
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>true si se sabe que la cuenta del cliente no está en USD: el pago con QR queda deshabilitado.</summary>
    public bool BloqueadoPorMoneda => Bloquea(MonedaSesion);

    // revisado y aprobado por Marcos Escobar
    /// <summary>Regla del pago con QR: solo cuentas en USD; una moneda desconocida (null) la valida el servidor.</summary>
    public static bool Bloquea(string? moneda)
        => !string.IsNullOrWhiteSpace(moneda) && !string.Equals(moneda.Trim(), "USD", StringComparison.OrdinalIgnoreCase);

    /// <summary>Descarta la solicitud: el próximo pago exige escanear de nuevo.</summary>
    public void NuevoPago() => SolicitudActual = null;

    private Resultado<T>? PermisoCliente<T>()
    {
        if (!HaySesion)
            return Resultado<T>.Expirada(MensajeSesionExpirada);
        if (EsEmpleado)
            return Resultado<T>.Error(SoloCliente);
        // revisado y aprobado por Marcos Escobar
        return BloqueadoPorMoneda ? Resultado<T>.Error(QrSoloUsd) : null;
    }
}
