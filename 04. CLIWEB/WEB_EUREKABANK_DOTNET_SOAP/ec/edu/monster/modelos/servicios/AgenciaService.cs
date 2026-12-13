using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Client-side access to the SOAP AgenciaWebService. listarAgenciasActivas is public (the map of
/// ECUD7 needs no login); listarAgencias, registrarAgencia and cambiarEstadoAgencia are for the
/// Empleado (ECUD9) and carry the session token. Every failure comes back as Ok = false with a
/// message to show; a rejected token also sets SesionExpirada.
/// </summary>
public class AgenciaService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioAgencia, RutasSoap.ContratoAgencia)
{
    public const string NoSePudieronListar = "No se pudieron consultar las agencias";
    public const string NoSePudoRegistrar = "No se pudo registrar la agencia";
    public const string NoSePudoCambiar = "No se pudo cambiar el estado de la agencia";

    /// <summary>ACTIVA agencies for the public map (no token).</summary>
    public Task<ListaAgencias> ListarAgenciasActivasAsync()
        => ListarAsync(Peticion("listarAgenciasActivas"));

    /// <summary>Every agency, active or not (Empleado).</summary>
    public Task<ListaAgencias> ListarAgenciasAsync(string token)
        => ListarAsync(Peticion("listarAgencias").Parametro("token", token));

    /// <summary>Registers an agency; it is stored ACTIVA. Empty optional fields are not sent.</summary>
    public Task<ResultadoAgencia> RegistrarAgenciaAsync(string token, string codigo, string nombre, string direccion,
        string ciudad, string provincia, string? telefono, string? correo, decimal latitud, decimal longitud,
        string? horario, string? servicios)
        => AgenciaAsync(Peticion("registrarAgencia")
            .Parametro("token", token)
            .Parametro("codigo", codigo)
            .Parametro("nombre", nombre)
            .Parametro("direccion", direccion)
            .Parametro("ciudad", ciudad)
            .Parametro("provincia", provincia)
            .Parametro("telefono", Opcional(telefono))
            .Parametro("correo", Opcional(correo))
            .Numero("latitud", latitud)
            .Numero("longitud", longitud)
            .Parametro("horario", Opcional(horario))
            .Parametro("servicios", Opcional(servicios)), NoSePudoRegistrar);

    /// <summary>estado: ACTIVA or INACTIVA. Only ACTIVA agencies appear on the map.</summary>
    public Task<ResultadoAgencia> CambiarEstadoAgenciaAsync(string token, string codigo, string estado)
        => AgenciaAsync(Peticion("cambiarEstadoAgencia")
            .Parametro("token", token)
            .Parametro("codigo", codigo)
            .Parametro("estado", estado), NoSePudoCambiar);

    private async Task<ListaAgencias> ListarAsync(SoapConstructorPeticion peticion)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(peticion);
            if (respuesta.Estado() is null)
                return ListaAgencias.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudieronListar);
                return ListaAgencias.Error(mensaje, EsTokenInvalido(mensaje));
            }
            List<Agencia> agencias = respuesta.Registros("codigo").Select(Leer).ToList();
            return new ListaAgencias(true, respuesta.Texto("mensaje") ?? "", agencias);
        }
        catch (Exception e)
        {
            return ListaAgencias.Error(Mensaje(e));
        }
    }

    private async Task<ResultadoAgencia> AgenciaAsync(SoapConstructorPeticion peticion, string porDefecto)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(peticion);
            if (respuesta.Estado() is null)
                return ResultadoAgencia.Error(RespuestaIncompleta);
            string mensaje = MensajeServidor(respuesta.Texto("mensaje"), porDefecto);
            if (!respuesta.EsOk())
                return ResultadoAgencia.Error(mensaje, EsTokenInvalido(mensaje));

            // An OK without the stored agency is not a confirmation
            IReadOnlyDictionary<string, string>? agencia = respuesta.Registros("codigo").FirstOrDefault();
            return agencia is null
                ? ResultadoAgencia.Error(porDefecto)
                : new ResultadoAgencia(true, mensaje, Leer(agencia));
        }
        catch (Exception e)
        {
            return ResultadoAgencia.Error(Mensaje(e));
        }
    }

    private static Agencia Leer(IReadOnlyDictionary<string, string> r) => new(
        Valor(r, "codigo"), Valor(r, "nombre"), Valor(r, "direccion"), Valor(r, "ciudad"), Valor(r, "provincia"),
        Valor(r, "telefono"), Valor(r, "correo"), Valor(r, "latitud"), Valor(r, "longitud"), Valor(r, "horario"),
        Valor(r, "servicios"), Valor(r, "estadoAgencia"), Valor(r, "empleadoRegistro"),
        Formatos.Fecha(Valor(r, "fechaRegistro")));

    private static string Valor(IReadOnlyDictionary<string, string> registro, string nombre)
        => registro.TryGetValue(nombre, out string? valor) ? valor : "";

    private static string? Opcional(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
