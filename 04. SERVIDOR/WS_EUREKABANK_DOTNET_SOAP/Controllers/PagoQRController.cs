using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Models.Repositories;
using WS_EUREKABANK_DOTNET_SOAP.Config;

namespace WS_EUREKABANK_DOTNET_SOAP.Controllers
{
  /// <summary>
  /// Pagos QR (Parte Práctica Dos). Reglas RQ01–RQ12 del taller. Reutiliza las validaciones
  /// de MovimientoController (importe, clave de la cuenta, cuenta propia, bloqueo de cuentas).
  /// </summary>
  public class PagoQRController
  {
    public const int MINUTOS_VIGENCIA = 10;
    public const string ESTABLECIMIENTO_NO_EXISTE = "El establecimiento no existe";
    public const string ESTABLECIMIENTO_INACTIVO = "El establecimiento no está activo";
    public const string SOLICITUD_NO_EXISTE = "La solicitud QR no existe";
    public const string SOLICITUD_PAGADA = "Esta solicitud QR ya fue pagada";
    public const string SOLICITUD_CANCELADA = "Esta solicitud QR fue cancelada";
    public const string SOLICITUD_VENCIDA = "Esta solicitud QR venció";
    public const string ERROR_PAGO = "No se pudo registrar el pago, intente nuevamente";
    public const string ERROR_GENERAL = "No se pudo completar la operación de pagos QR";

    private static readonly PagoQRRepository repository = new PagoQRImplRepository();
    private static readonly ICuentaRepository cuentaRepo = new CuentaImplRepository();

    // Un error de dominio sale con su mensaje; cualquier otro error se muestra genérico (sin detalles de SQL)
    public class PagoQRException : Exception
    {
      public PagoQRException(string mensaje) : base(mensaje) { }
    }

    public static EstablecimientosResponseDTO ConsultarEstablecimientos(Sesion? sesion)
    {
      AutorizarEmpleado(sesion);
      var resultado = new EstablecimientosResponseDTO { Estado = EstadosEnum.OK, Mensaje = "Consulta de establecimientos exitosa" };
      foreach (Establecimiento e in repository.ConsultarEstablecimientos())
        resultado.Establecimientos.Add(new EstablecimientoDTO { Id = e.Id, Nombre = e.Nombre, Activo = e.Activo });
      return resultado;
    }

    // RQ01 (establecimiento activo), RQ03 (importe mayor que cero). Solo el empleado crea la solicitud.
    public static SolicitudQRResponseDTO CrearSolicitud(Sesion? sesion, int idEstablecimiento, decimal importe)
    {
      AutorizarEmpleado(sesion);
      Dominio(() => { MovimientoController.ValidarImporte(importe); return true; });

      Establecimiento establecimiento = repository.GetEstablecimiento(idEstablecimiento)
        ?? throw new PagoQRException(ESTABLECIMIENTO_NO_EXISTE);
      if (!establecimiento.Activo)
        throw new PagoQRException(ESTABLECIMIENTO_INACTIVO);

      // Token aleatorio de 32 bytes en base64url: no predecible y sin información sensible
      string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');

      SolicitudPagoQR creada = repository.InsertSolicitud(token, idEstablecimiento, importe, MINUTOS_VIGENCIA);

      return new SolicitudQRResponseDTO
      {
        Estado = EstadosEnum.OK,
        Mensaje = "Solicitud QR creada",
        Token = creada.Token,
        IdEstablecimiento = creada.IdEstablecimiento,
        Comercio = establecimiento.Nombre,
        Importe = creada.Importe,
        FechaExpiracion = creada.FechaExpiracion,
        EstadoSolicitud = creada.Estado,
        Vigente = true
      };
    }

    // Cualquier sesión válida puede ver los datos del comercio antes de pagar (RQ04 se exige al pagar)
    public static SolicitudQRResponseDTO ConsultarSolicitud(Sesion? sesion, string? tokenSolicitud)
    {
      if (sesion == null)
        throw new PagoQRException(MovimientoController.TOKEN_INVALIDO);

      SolicitudPagoQR? solicitud = string.IsNullOrEmpty(tokenSolicitud)
        ? null
        : Dominio(() => repository.GetSolicitudByToken(tokenSolicitud));
      if (solicitud == null)
        throw new PagoQRException(SOLICITUD_NO_EXISTE);

      return new SolicitudQRResponseDTO
      {
        Estado = EstadosEnum.OK,
        Mensaje = "Consulta de solicitud QR exitosa",
        Token = solicitud.Token,
        IdEstablecimiento = solicitud.IdEstablecimiento,
        Comercio = solicitud.Comercio,
        Importe = solicitud.Importe,
        FechaExpiracion = solicitud.FechaExpiracion,
        EstadoSolicitud = EstadoVisible(solicitud),
        Vigente = EsPagable(solicitud)
      };
    }

    // RQ04 cliente autenticado, RQ05 solo cuentas propias, RQ06/RQ07 cuenta activa y saldo,
    // RQ08 un solo pago por QR, RQ09 débito y crédito en una transacción, RQ10 referencia única,
    // RQ12 solicitud vigente.
    public static PagoQRResponseDTO Pagar(Sesion? sesion, string? tokenSolicitud, string? cuentaOrigen, string? clave)
    {
      if (sesion == null)
        throw new PagoQRException(MovimientoController.TOKEN_INVALIDO);
      if (!sesion.EsCliente)
        throw new PagoQRException(MovimientoController.NO_PERMITIDA);

      // Propiedad de la cuenta y clave de la cuenta, antes de tocar saldos
      Dominio(() =>
      {
        MovimientoController.Autorizar(sesion, "TRANSFERENCIA", cuentaOrigen);
        MovimientoController.ValidarClaveCuenta(cuentaOrigen, clave);
        return true;
      });

      decimal importe = 0;
      string comercio = "";
      PagoQR? pagoRegistrado = null;
      double saldoNuevo = 0;

      try
      {
        using (SqlConnection connection = DBConfig.GetConnection())
        {
          connection.Open();

          using (SqlTransaction transaction = connection.BeginTransaction())
          {
            try
            {
              SolicitudPagoQR solicitud = repository.GetSolicitudParaPagar(connection, transaction, tokenSolicitud ?? "")
                ?? throw new PagoQRException(SOLICITUD_NO_EXISTE);

              if (solicitud.Estado == "CONFIRMADO")
                throw new PagoQRException(SOLICITUD_PAGADA);
              if (solicitud.Estado == "CANCELADO")
                throw new PagoQRException(SOLICITUD_CANCELADA);
              if (solicitud.Estado != "PENDIENTE" || !solicitud.Vigente)
                throw new PagoQRException(SOLICITUD_VENCIDA);
              if (!solicitud.EstablecimientoActivo)
                throw new PagoQRException(ESTABLECIMIENTO_INACTIVO);

              importe = solicitud.Importe;
              comercio = solicitud.Comercio;
              double valor = (double)importe;

              // Mismo orden de bloqueo que las transferencias: evita esperas cruzadas
              Cuenta origen;
              Cuenta destino;
              if (string.CompareOrdinal(cuentaOrigen, solicitud.CuentaReceptora) < 0)
              {
                origen = BloquearDominio(connection, transaction, cuentaOrigen, MovimientoController.CUENTA_NO_EXISTE, MovimientoController.CUENTA_INACTIVA);
                destino = BloquearDominio(connection, transaction, solicitud.CuentaReceptora, MovimientoController.DESTINO_NO_EXISTE, MovimientoController.DESTINO_INACTIVO);
              }
              else
              {
                destino = BloquearDominio(connection, transaction, solicitud.CuentaReceptora, MovimientoController.DESTINO_NO_EXISTE, MovimientoController.DESTINO_INACTIVO);
                origen = BloquearDominio(connection, transaction, cuentaOrigen, MovimientoController.CUENTA_NO_EXISTE, MovimientoController.CUENTA_INACTIVA);
              }

              if (origen.Id == destino.Id)
                throw new PagoQRException(MovimientoController.CUENTAS_IGUALES);
              if (valor > origen.Saldo)
                throw new PagoQRException("Saldo insuficiente");

              origen.Saldo -= valor;
              cuentaRepo.UpdateCuenta(connection, transaction, origen);
              destino.Saldo += valor;
              cuentaRepo.UpdateCuenta(connection, transaction, destino);
              saldoNuevo = origen.Saldo;

              // El movimiento usa el tipo TRANSFERENCIA existente; el detalle del pago QR queda en PAGOS_QR
              new MovimientoImplRepository().RegisterMovimiento(connection, transaction, new Movimiento
              {
                Tipo = "TRANSFERENCIA",
                CuentaOrigen = origen.Id,
                CuentaDestino = destino.Id,
                Valor = valor
              });

              repository.MarcarConfirmada(connection, transaction, solicitud.Id);

              pagoRegistrado = repository.InsertPago(connection, transaction, new PagoQR
              {
                IdSolicitud = solicitud.Id,
                CuentaOrigen = origen.Id,
                CuentaDestino = destino.Id,
                Importe = importe
              });

              transaction.Commit();
            }
            catch
            {
              try { transaction.Rollback(); } catch (Exception) { }
              throw;
            }
          }
        }
      }
      catch (SqlException)
      {
        throw new PagoQRException(ERROR_PAGO);
      }

      return new PagoQRResponseDTO
      {
        Estado = EstadosEnum.OK,
        Mensaje = "Pago QR registrado correctamente",
        IdPago = pagoRegistrado!.Id,
        Referencia = pagoRegistrado.Referencia.ToString(),
        Comercio = comercio,
        Importe = importe,
        CuentaOrigen = cuentaOrigen!,
        FechaPago = pagoRegistrado.FechaPago,
        NuevoSaldo = Convert.ToDecimal(saldoNuevo)
      };
    }

    // Historial de pagos QR: el cliente ve su cuenta; el empleado, cualquiera (igual que consultarMovimientos)
    public static ConsultaPagosQRResponseDTO ConsultarPagos(Sesion? sesion, string? cuenta)
    {
      if (sesion == null)
        throw new PagoQRException(MovimientoController.TOKEN_INVALIDO);
      Dominio(() => MovimientoController.GetCuentaConsultable(sesion, cuenta));

      var resultado = new ConsultaPagosQRResponseDTO { Estado = EstadosEnum.OK, Mensaje = "Consulta de pagos QR exitosa" };
      foreach (PagoQR p in repository.ConsultarPagosPorCuenta(cuenta ?? ""))
      {
        resultado.Pagos.Add(new PagoQRDTO
        {
          IdPago = p.Id,
          Referencia = p.Referencia.ToString(),
          Comercio = p.Comercio,
          CuentaOrigen = p.CuentaOrigen,
          Importe = p.Importe,
          FechaPago = p.FechaPago,
          Estado = p.Estado
        });
      }
      return resultado;
    }

    // Los errores de las validaciones reutilizadas llegan como Exception con mensaje de dominio:
    // se convierten a PagoQRException para mostrar su mensaje. Los errores de SQL se dejan pasar.
    private static T Dominio<T>(Func<T> operacion)
    {
      try
      {
        return operacion();
      }
      catch (PagoQRException)
      {
        throw;
      }
      catch (SqlException)
      {
        throw;
      }
      catch (Exception e)
      {
        throw new PagoQRException(e.Message);
      }
    }

    private static Cuenta BloquearDominio(SqlConnection connection, SqlTransaction transaction, string? id, string noExiste, string inactiva) =>
      Dominio(() => MovimientoController.Bloquear(connection, transaction, id, noExiste, inactiva));

    private static void AutorizarEmpleado(Sesion? sesion)
    {
      if (sesion == null)
        throw new PagoQRException(MovimientoController.TOKEN_INVALIDO);
      if (sesion.EsCliente)
        throw new PagoQRException(MovimientoController.NO_PERMITIDA);
    }

    private static bool EsPagable(SolicitudPagoQR s) =>
      s.Estado == "PENDIENTE" && s.Vigente && s.EstablecimientoActivo;

    // Estado que ve el usuario: una PENDIENTE vencida se muestra como EXPIRADO (Tabla 26)
    private static string EstadoVisible(SolicitudPagoQR s) =>
      s.Estado == "PENDIENTE" && !s.Vigente ? "EXPIRADO" : s.Estado;
  }
}
