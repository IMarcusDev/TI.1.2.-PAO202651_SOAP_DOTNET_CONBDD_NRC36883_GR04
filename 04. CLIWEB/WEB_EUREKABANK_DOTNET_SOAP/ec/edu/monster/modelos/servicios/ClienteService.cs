using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

/// <summary>Client-side access to the SOAP ClienteWebService (RF02 registrar, RF03 consultar).</summary>
public class ClienteService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioCliente, RutasSoap.ContratoCliente)
{
    public const string NoSePudoConsultar = "No se pudieron consultar los clientes";
    public const string NoSePudoRegistrar = "No se pudo registrar el cliente";

    /// <summary>All clients, in the order the server gives them.</summary>
    public async Task<ClientesResultado> ConsultarClientesAsync(string token)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarClientes")
                .Parametro("token", token));
            if (respuesta.Estado() is null)
                return ClientesResultado.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoConsultar);
                return ClientesResultado.Error(mensaje, EsTokenInvalido(mensaje));
            }

            var clientes = respuesta.Registros("cuenta")
                .Select(registro => new ClienteConsultado(
                    Valor(registro, "cuenta"),
                    Valor(registro, "usuario"),
                    Valor(registro, "nombre"),
                    Valor(registro, "apellido"),
                    Valor(registro, "direccion"),
                    Valor(registro, "dni"),
                    Valor(registro, "estado")))
                .ToList();

            return new ClientesResultado(true, respuesta.Texto("mensaje") ?? "", clientes);
        }
        catch (Exception e)
        {
            return ClientesResultado.Error(Mensaje(e));
        }
    }

    /// <summary>Registers a client. The password goes to the server as typed; the server hashes it.</summary>
    public async Task<RegistroClienteResultado> RegistrarClienteAsync(string token, NuevoClienteForm datos)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("registrarCliente")
                .Parametro("token", token)
                .Parametro("cuenta", datos.Cuenta)
                .Parametro("usuario", datos.Usuario)
                .Parametro("clave", datos.Clave)
                .Parametro("nombre", datos.Nombre)
                .Parametro("apellido", datos.Apellido)
                .Parametro("direccion", datos.Direccion)
                .Parametro("dni", datos.Dni));
            if (respuesta.Estado() is null)
                return RegistroClienteResultado.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoRegistrar);
                return RegistroClienteResultado.Error(mensaje, EsTokenInvalido(mensaje));
            }

            return new RegistroClienteResultado(true, respuesta.Texto("mensaje") ?? "", respuesta.Texto("numeroCuenta") ?? "");
        }
        catch (Exception e)
        {
            return RegistroClienteResultado.Error(Mensaje(e));
        }
    }

    private static string Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : "";
}
