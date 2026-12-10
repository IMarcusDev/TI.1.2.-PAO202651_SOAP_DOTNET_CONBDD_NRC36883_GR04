using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  public class CuentaWebService : ICuentaWebService
  {
    private const string NO_PERMITIDA = "Operación no permitida para su perfil";

    public ConsultaCuentasResponseDTO ConsultarCuentas(string token)
    {
      var sesion = TokenService.GetSesion(token);
      if (sesion == null)
        return Error("Token inválido o sesión expirada");

      // Solo el cliente tiene cuentas propias; el empleado no consulta cuentas por este servicio.
      if (!sesion.EsCliente)
        return Error(NO_PERMITIDA);

      try
      {
        // Mismos helpers que consultarMovimientos: la cuenta y el titular salen de la sesión.
        var datos = MovimientoController.GetCuentaConsultable(sesion, sesion.Codigo);
        var titular = LoginController.GetUsuarioById(sesion.Codigo);

        return new ConsultaCuentasResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de cuentas exitosa",
          Cuentas = new List<CuentaDTO>
          {
            new CuentaDTO
            {
              NumeroCuenta = datos.Id,
              Titular = titular.Nombre,
              Saldo = MovimientoDTO.Monto(datos.Saldo),
              EstadoCuenta = datos.Estado
            }
          }
        };
      }
      catch (Exception e)
      {
        return Error(e.Message);
      }
    }

    private static ConsultaCuentasResponseDTO Error(string mensaje) => new ConsultaCuentasResponseDTO
    {
      Estado = EstadosEnum.ERROR,
      Mensaje = mensaje
    };
  }
}
