using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Enums;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Servicios;

namespace MOV_EUREKABANK_DOTNET_SOAP.Pruebas;

public static class PruebasOperacionControlador
{
    /// <summary>Repositorio en memoria que recuerda la última solicitud y responde lo que se le indique.</summary>
    private sealed class RepositorioFalso : IMovimientoRepositorio
    {
        public SolicitudOperacion? Ultima { get; private set; }
        public Resultado<Comprobante>? Respuesta { get; set; }
        // revisado y aprobado por Marcos Escobar: moneda de la cuenta, consulta y cotización simuladas
        public string Moneda { get; set; } = "USD";
        public Resultado<ConsultaMovimientos>? Consulta { get; set; }
        public Resultado<Cotizacion>? Cotizacion { get; set; }
        public List<string> Consultadas { get; } = [];
        public List<string> Cotizadas { get; } = [];

        public Task<Resultado<ConsultaMovimientos>> ConsultarMovimientosAsync(string token, string cuenta)
        {
            Consultadas.Add(cuenta);
            var datos = new Cuenta(cuenta, "Ana Pérez", Moneda, 500.00m, "ACTIVO");
            return Task.FromResult(Consulta ?? Resultado<ConsultaMovimientos>.Ok(new ConsultaMovimientos(datos, []), "ok"));
        }

        public Task<Resultado<Cotizacion>> CotizarTransferenciaAsync(string token, string cuentaOrigen, string cuentaDestino, decimal importe)
        {
            Cotizadas.Add($"{cuentaOrigen}>{cuentaDestino}:{importe}");
            return Task.FromResult(Cotizacion ?? Resultado<Cotizacion>.Ok(
                new Cotizacion(false, importe, Moneda, Moneda, importe, null, ""), "ok"));
        }

        public Task<Resultado<Comprobante>> RegistrarAsync(string token, SolicitudOperacion solicitud)
        {
            Ultima = solicitud;
            return Task.FromResult(Respuesta ?? Resultado<Comprobante>.Ok(new Comprobante(solicitud, "7", 400.00m, DateTime.Now), "ok"));
        }
    }

    private static SesionServicio Sesion(Perfil perfil)
    {
        var sesion = new SesionServicio();
        sesion.Iniciar(new Sesion("tok", perfil, "Usuario", perfil == Perfil.Cliente ? "00100001" : null));
        return sesion;
    }

    public static Ejecutor Crear()
    {
        var e = new Ejecutor();

        e.Caso("Cliente: solo puede retirar o transferir, y sin clave", () =>
        {
            var controlador = new OperacionControlador(new RepositorioFalso(), Sesion(Perfil.Cliente));

            Afirmar.Falso(controlador.TiposDisponibles().Contains(TipoOperacion.Deposito), "el cliente no deposita");
            Afirmar.Falso(controlador.PideCuenta, "no pide cuenta");
            Afirmar.Falso(controlador.PideClave(TipoOperacion.Retiro), "no pide clave");
            Afirmar.Igual(Campo.Ninguno, controlador.Validar(TipoOperacion.Deposito, "", "", "10", "").Campo);
        });
        e.Caso("Cliente: opera sobre la cuenta de su sesión con clave vacía", async () =>
        {
            var repositorio = new RepositorioFalso();
            SesionServicio sesion = Sesion(Perfil.Cliente);
            var controlador = new OperacionControlador(repositorio, sesion);
            await controlador.CargarCuentaClienteAsync();

            SolicitudOperacion solicitud = controlador.Preparar(TipoOperacion.Retiro, "99999999", "", "100", "123456");
            Afirmar.Verdadero((await controlador.RegistrarAsync(solicitud)).Exito, "debía registrar");

            Afirmar.Igual("00100001", repositorio.Ultima!.Cuenta);
            Afirmar.Igual("", repositorio.Ultima.Clave);
            Afirmar.Igual(400.00m, sesion.CuentaCliente!.Saldo);
        });
        e.Caso("Empleado: debe ingresar la clave en retiro y transferencia", () =>
        {
            var controlador = new OperacionControlador(new RepositorioFalso(), Sesion(Perfil.Empleado));

            Afirmar.Verdadero(controlador.PideClave(TipoOperacion.Retiro), "pide clave en retiro");
            Afirmar.Falso(controlador.PideClave(TipoOperacion.Deposito), "no pide clave en depósito");
            Afirmar.Igual(Campo.Clave, controlador.Validar(TipoOperacion.Retiro, "00100001", "", "50", "").Campo);
            Afirmar.Verdadero(controlador.Validar(TipoOperacion.Deposito, "00100001", "", "50", "").Valido, "depósito válido");
        });
        e.Caso("Transferencia: rechaza cuentas iguales", () =>
        {
            var controlador = new OperacionControlador(new RepositorioFalso(), Sesion(Perfil.Empleado));

            ValidacionResultado resultado = controlador.Validar(TipoOperacion.Transferencia, "00100001", "00100001", "10", "123456");

            Afirmar.Igual(Campo.Destino, resultado.Campo);
            Afirmar.Igual("La cuenta de origen y la de destino deben ser diferentes", resultado.Mensaje);
        });
        e.Caso("Registrar con token inválido borra la sesión", async () =>
        {
            var repositorio = new RepositorioFalso { Respuesta = Resultado<Comprobante>.Expirada("expiró") };
            SesionServicio sesion = Sesion(Perfil.Empleado);
            var controlador = new OperacionControlador(repositorio, sesion);

            SolicitudOperacion solicitud = controlador.Preparar(TipoOperacion.Deposito, "00100001", "", "10", "");
            Afirmar.Verdadero((await controlador.RegistrarAsync(solicitud)).SesionExpirada, "sesión expirada");
            Afirmar.Nulo(sesion.Sesion);
        });

        // ---------- Cuentas multimoneda (revisado y aprobado por Marcos Escobar) ----------
        e.Caso("Cliente en JPY: el importe no admite decimales y la solicitud lleva la moneda", async () =>
        {
            var repositorio = new RepositorioFalso { Moneda = "JPY" };
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Cliente));
            await controlador.CargarCuentaClienteAsync();

            ValidacionResultado resultado = controlador.Validar(TipoOperacion.Retiro, "", "", "100.50", "");
            Afirmar.Igual(Campo.Importe, resultado.Campo);
            Afirmar.Igual(ValidadorDatos.ImporteJpy, resultado.Mensaje);
            Afirmar.Igual("JPY", controlador.Preparar(TipoOperacion.Retiro, "", "", "100", "").Moneda);
        });
        e.Caso("Transferencia: se cotiza antes de confirmar y entre monedas trae lo acreditado", async () =>
        {
            var repositorio = new RepositorioFalso
            {
                Cotizacion = Resultado<Cotizacion>.Ok(new Cotizacion(true, 20m, "USD", "EUR", 17.26m, 0.8630m, "2026-12-12"), "ok"),
            };
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Cliente));
            SolicitudOperacion solicitud = controlador.Preparar(TipoOperacion.Transferencia, "", "00200001", "20", "");

            Resultado<SolicitudOperacion> r = await controlador.RevisarAsync(solicitud);

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual("00100001>00200001:20.00", repositorio.Cotizadas.Single());
            Afirmar.Verdadero(r.Datos!.ConConversion, "con conversión");
            Afirmar.Igual("USD", r.Datos.Moneda);
            Afirmar.Igual(17.26m, r.Datos.Cotizacion!.Acreditado()!.Importe);
        });
        e.Caso("Transferencia en la misma moneda: sin conversión y con la moneda de origen", async () =>
        {
            var repositorio = new RepositorioFalso { Moneda = "EUR" };
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Empleado));
            SolicitudOperacion solicitud = controlador.Preparar(TipoOperacion.Transferencia, "00200001", "00200005", "20", "333333");

            Resultado<SolicitudOperacion> r = await controlador.RevisarAsync(solicitud);

            Afirmar.Falso(r.Datos!.ConConversion, "misma moneda");
            Afirmar.Igual("EUR", r.Datos.Moneda);
        });
        e.Caso("Transferencia que no se puede cotizar: muestra el mensaje y no se confirma", async () =>
        {
            var repositorio = new RepositorioFalso { Cotizacion = Resultado<Cotizacion>.Error("No se pudo cotizar la transferencia") };
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Cliente));

            Resultado<SolicitudOperacion> r = await controlador.RevisarAsync(controlador.Preparar(TipoOperacion.Transferencia, "", "00200001", "20", ""));

            Afirmar.Falso(r.Exito, "no debía seguir");
            Afirmar.Igual("No se pudo cotizar la transferencia", r.Mensaje);
            Afirmar.Nulo(repositorio.Ultima);
        });
        e.Caso("Cotización con token inválido: sesión expirada", async () =>
        {
            var repositorio = new RepositorioFalso { Cotizacion = Resultado<Cotizacion>.Expirada("expiró") };
            SesionServicio sesion = Sesion(Perfil.Cliente);
            var controlador = new OperacionControlador(repositorio, sesion);

            Resultado<SolicitudOperacion> r = await controlador.RevisarAsync(controlador.Preparar(TipoOperacion.Transferencia, "", "00200001", "20", ""));

            Afirmar.Verdadero(r.SesionExpirada, "sesión expirada");
            Afirmar.Nulo(sesion.Sesion);
        });
        e.Caso("Empleado: el depósito lee la moneda de la cuenta y en JPY rechaza decimales", async () =>
        {
            var repositorio = new RepositorioFalso { Moneda = "JPY" };
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Empleado));

            Resultado<SolicitudOperacion> conDecimales = await controlador.RevisarAsync(controlador.Preparar(TipoOperacion.Deposito, "00200002", "", "10.50", ""));
            Resultado<SolicitudOperacion> entero = await controlador.RevisarAsync(controlador.Preparar(TipoOperacion.Deposito, "00200002", "", "1000", ""));

            Afirmar.Igual(ValidadorDatos.ImporteJpy, conDecimales.Mensaje);
            Afirmar.Igual("JPY", entero.Datos!.Moneda);
            Afirmar.Igual("00200002|00200002", string.Join("|", repositorio.Consultadas));
        });
        e.Caso("Empleado: si no se puede leer la moneda, sigue sin código y valida el servidor", async () =>
        {
            var repositorio = new RepositorioFalso { Consulta = Resultado<ConsultaMovimientos>.Error("La cuenta no existe") };
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Empleado));

            Resultado<SolicitudOperacion> r = await controlador.RevisarAsync(controlador.Preparar(TipoOperacion.Retiro, "00100009", "", "10.50", "123456"));

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Nulo(r.Datos!.Moneda);
        });
        e.Caso("Cliente: el retiro no consulta ni cotiza", async () =>
        {
            var repositorio = new RepositorioFalso();
            var controlador = new OperacionControlador(repositorio, Sesion(Perfil.Cliente));

            Resultado<SolicitudOperacion> r = await controlador.RevisarAsync(controlador.Preparar(TipoOperacion.Retiro, "", "", "10", ""));

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual(0, repositorio.Consultadas.Count + repositorio.Cotizadas.Count);
        });

        return e;
    }
}
