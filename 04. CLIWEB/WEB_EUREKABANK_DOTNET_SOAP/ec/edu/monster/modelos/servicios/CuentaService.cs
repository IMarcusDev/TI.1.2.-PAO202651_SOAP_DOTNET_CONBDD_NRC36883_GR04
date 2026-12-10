using ec.edu.monster.config;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.soap;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.modelos.servicios;

/// <summary>
/// Client-side access to the SOAP CuentaWebService (consultarCuentas). The server takes the
/// account from the token, so this service never sends an account number.
/// </summary>
public class CuentaService(ITransporte transporte, IOptions<ServidorOptions> opciones)
    : ServicioSoap(transporte, opciones, RutasSoap.ServicioCuenta, RutasSoap.ContratoCuenta)
{
    public const string NoSePudoConsultar = "No se pudieron consultar las cuentas";

    /// <summary>The Cliente's own account with its balance.</summary>
    public async Task<CuentaResultado> ConsultarCuentaAsync(string token)
    {
        try
        {
            SoapLectorRespuesta respuesta = await EnviarAsync(Peticion("consultarCuentas")
                .Parametro("token", token));
            if (respuesta.Estado() is null)
                return CuentaResultado.Error(RespuestaIncompleta);
            if (!respuesta.EsOk())
            {
                string mensaje = MensajeServidor(respuesta.Texto("mensaje"), NoSePudoConsultar);
                return CuentaResultado.Error(mensaje, EsTokenInvalido(mensaje));
            }

            var cuenta = new CuentaConsultada(
                respuesta.Texto("numeroCuenta") ?? "",
                respuesta.Texto("titular") ?? "",
                respuesta.Texto("moneda") ?? "",
                Formatos.Decimal(respuesta.Texto("saldo")),
                respuesta.Texto("estadoCuenta") ?? "");

            return new CuentaResultado(true, respuesta.Texto("mensaje") ?? "", cuenta);
        }
        catch (Exception e)
        {
            return CuentaResultado.Error(Mensaje(e));
        }
    }
}
