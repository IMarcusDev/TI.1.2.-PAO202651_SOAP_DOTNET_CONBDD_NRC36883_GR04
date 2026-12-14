using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Models.Repositories;
using System.Collections.Generic;
//revisado y aprovado por Marcos Escobar
using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Controllers
{
  public class MovimientoController
  {
    // revisado y aprobado por Marcos Escobar
    // Ya no son readonly: las pruebas los reemplazan con UsarRepositorios (repositorios en memoria).
    private static volatile IMovimientoRepository repository = new MovimientoImplRepository();
    private static volatile ICuentaRepository cuentaRepo = new CuentaImplRepository();
    private static volatile ILoginRepository loginRepo = new LoginImplRepository();
    // revisado y aprobado por Marcos Escobar
    private static volatile IConversionRepository conversionRepo = new ConversionImplRepository();

    //revisado y aprovado por Marcos Escobar
    public const string TOKEN_INVALIDO = "Token inválido o sesión expirada";
    public const string NO_PERMITIDA = "Operación no permitida para su perfil";
    public const string CUENTA_NO_EXISTE = "La cuenta no existe";
    public const string CUENTA_INACTIVA = "La cuenta no se encuentra activa";
    public const string DESTINO_NO_EXISTE = "La cuenta destino no existe";
    public const string DESTINO_INACTIVO = "La cuenta destino no se encuentra activa";
    public const string CUENTAS_IGUALES = "La cuenta de origen y la de destino deben ser diferentes";
    public const string CLAVE_INCORRECTA = "Clave de cuenta incorrecta";
    public const string IMPORTE_INVALIDO = "El importe debe ser mayor que cero y tener como máximo dos decimales";
    public const string ERROR_REGISTRO = "No se pudo registrar la operación, intente nuevamente";
    // revisado y aprobado por Marcos Escobar
    public const string IMPORTE_JPY = "El importe en JPY no admite decimales";
    public const string SALDO_INSUFICIENTE = "Saldo insuficiente";
    public const string COTIZACION_OK = "Cotización realizada correctamente";

    // revisado y aprobado por Marcos Escobar
    /// <summary>Cuentas ya validadas por ValidarDatos (la de destino es null si no es transferencia).</summary>
    public record CuentasValidadas(Cuenta Cuenta, Cuenta? Destino);

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Resultado de cotizarTransferencia: monedas de las dos cuentas, importe debitado y, si
    /// las monedas son distintas, la conversión (tasa, fecha e importe acreditado).
    /// </summary>
    public record Cotizacion(string MonedaOrigen, string MonedaDestino, decimal Importe, Conversion? Conversion)
    {
      public bool ConConversion => Conversion != null;
      public decimal ImporteConvertido => Conversion?.ImporteConvertido ?? Importe;
    }

    // revisado y aprobado por Marcos Escobar
    // Solo para las pruebas: reemplaza los repositorios por otros en memoria.
    internal static void UsarRepositorios(
      IMovimientoRepository movimientos, ICuentaRepository cuentas, ILoginRepository login, IConversionRepository conversiones
    )
    {
      repository = movimientos;
      cuentaRepo = cuentas;
      loginRepo = login;
      conversionRepo = conversiones;
    }

    // revisado y aprobado por Marcos Escobar
    internal static void RestaurarRepositorios()
    {
      UsarRepositorios(
        new MovimientoImplRepository(), new CuentaImplRepository(), new LoginImplRepository(), new ConversionImplRepository()
      );
    }

    public static List<Movimiento> GetMovimientosByUserId(string id)
    {
      return MovimientoController.repository.GetMovimientosByUserId(id);
    }

    //revisado y aprovado por Marcos Escobar
    // Las validaciones originales se mantienen; la actualización del saldo y el registro
    // del movimiento ahora van en una sola transacción con la fila de la cuenta bloqueada.
    // revisado y aprobado por Marcos Escobar: el importe va en la moneda de la cuenta (JPY sin decimales).
    public static Movimiento RegisterDeposito(Movimiento m)
    {
      if (!m.Tipo.Equals("DEPOSITO"))
        throw new Exception("El movimiento no es depósito");
      if (m.Valor <= 0)
        throw new Exception("El valor debe ser mayor a cero");

      // Perfil de Empleado
      Usuario empleado = loginRepo.GetUsuario(m.CuentaOrigen);
      if (!empleado.Tipo.Equals("Empleado"))
        throw new Exception("Usuario no es empleado");

      return EnTransaccion((connection, transaction) =>
      {
        // Cuenta existente y activa
        Cuenta destino = Bloquear(connection, transaction, m.CuentaDestino, CUENTA_NO_EXISTE, CUENTA_INACTIVA);
        ValidarImporteEnMoneda((decimal)m.Valor, destino.Moneda);
        destino.Saldo += m.Valor;

        cuentaRepo.UpdateCuenta(connection, transaction, destino);

        Movimiento registrado = MovimientoController.repository.RegisterMovimiento(connection, transaction, m);
        registrado.NuevoSaldo = destino.Saldo;
        return registrado;
      });
    }

    //revisado y aprovado por Marcos Escobar
    // revisado y aprobado por Marcos Escobar: el importe va en la moneda de la cuenta (JPY sin decimales).
    public static Movimiento RegisterRetiro(Movimiento m)
    {
      if (!m.Tipo.Equals("RETIRO"))
        throw new Exception("El movimiento no es retiro");
      if (m.Valor <= 0)
        throw new Exception("El valor debe ser mayor a cero");

      // Un retiro no tiene cuenta destino (la columna tiene clave foránea hacia CUENTAS).
      m.CuentaDestino = "";

      return EnTransaccion((connection, transaction) =>
      {
        // Cuenta existente y activa
        Cuenta origen = Bloquear(connection, transaction, m.CuentaOrigen, CUENTA_NO_EXISTE, CUENTA_INACTIVA);
        ValidarImporteEnMoneda((decimal)m.Valor, origen.Moneda);

        // Cuenta con plata (se revisa con la fila bloqueada)
        if (m.Valor > origen.Saldo)
          throw new Exception(SALDO_INSUFICIENTE);

        origen.Saldo -= m.Valor;
        cuentaRepo.UpdateCuenta(connection, transaction, origen);

        Movimiento registrado = MovimientoController.repository.RegisterMovimiento(connection, transaction, m);
        registrado.NuevoSaldo = origen.Saldo;
        return registrado;
      });
    }

    //revisado y aprovado por Marcos Escobar
    // revisado y aprobado por Marcos Escobar
    // Operación heredada (transferencia): entre cuentas de distinta moneda convierte igual que
    // registrarTransferencia; ningún camino mueve dinero entre monedas sin conversión.
    public static Movimiento RegisterTransferencia(Movimiento m)
    {
      if (!m.Tipo.Equals("TRANSFERENCIA"))
        throw new Exception("El movimiento no es transferencia");
      if (m.Valor <= 0)
        throw new Exception("El valor debe ser mayor a cero");
      if (string.IsNullOrWhiteSpace(m.CuentaDestino))
        throw new Exception(DESTINO_NO_EXISTE);
      if (m.CuentaDestino == m.CuentaOrigen)
        throw new Exception(CUENTAS_IGUALES);

      Cuenta origen = CuentaValida(m.CuentaOrigen, CUENTA_NO_EXISTE, CUENTA_INACTIVA);
      Cuenta destino = CuentaValida(m.CuentaDestino, DESTINO_NO_EXISTE, DESTINO_INACTIVO);
      decimal importe = (decimal)m.Valor;
      ValidarImporteEnMoneda(importe, origen.Moneda);

      return Transferir(m, ConversionPara(origen, destino, importe));
    }

    // revisado y aprobado por Marcos Escobar
    // Con conversión, la fila de CONVERSIONES entra en la misma transacción que el movimiento
    // (RQF-003.1): si una falla, no queda ninguna de las dos. El origen se debita en su moneda
    // y el destino recibe el importe convertido a la suya.
    private static Movimiento Transferir(Movimiento m, Conversion? conversion)
    {
      return EnTransaccion((connection, transaction) =>
      {
        // Cuentas existentes y activas. Se bloquean en orden de número para que dos
        // transferencias cruzadas no se esperen mutuamente.
        Cuenta origen;
        Cuenta destino;
        if (string.CompareOrdinal(m.CuentaOrigen, m.CuentaDestino) < 0)
        {
          origen = Bloquear(connection, transaction, m.CuentaOrigen, CUENTA_NO_EXISTE, CUENTA_INACTIVA);
          destino = Bloquear(connection, transaction, m.CuentaDestino, DESTINO_NO_EXISTE, DESTINO_INACTIVO);
        }
        else
        {
          destino = Bloquear(connection, transaction, m.CuentaDestino, DESTINO_NO_EXISTE, DESTINO_INACTIVO);
          origen = Bloquear(connection, transaction, m.CuentaOrigen, CUENTA_NO_EXISTE, CUENTA_INACTIVA);
        }

        // Las monedas no cambian, pero se comprueba que la conversión corresponda a estas cuentas.
        bool distintas = origen.Moneda != destino.Moneda;
        if (distintas != (conversion != null))
          throw new Exception(ERROR_REGISTRO);

        // Cuenta origen con plata
        if (m.Valor > origen.Saldo)
          throw new Exception(SALDO_INSUFICIENTE);

        double acreditado = conversion == null ? m.Valor : (double)conversion.ImporteConvertido;

        origen.Saldo -= m.Valor;
        cuentaRepo.UpdateCuenta(connection, transaction, origen);

        destino.Saldo += acreditado;
        cuentaRepo.UpdateCuenta(connection, transaction, destino);

        Movimiento registrado = MovimientoController.repository.RegisterMovimiento(connection, transaction, m);
        registrado.NuevoSaldo = origen.Saldo;

        // revisado y aprobado por Marcos Escobar
        if (conversion != null)
        {
          conversion.IdMovimiento = int.Parse(registrado.Id);
          conversionRepo.RegistrarConversion(connection, transaction, conversion);
          registrado.Conversion = conversion;
        }
        return registrado;
      });
    }

    //revisado y aprovado por Marcos Escobar
    // Operaciones del ERS (registrarDeposito, registrarRetiro, registrarTransferencia):
    // revisa el perfil, el importe y la clave de la cuenta, y registra con los métodos de arriba.
    // revisado y aprobado por Marcos Escobar
    // Las reglas van en el orden de RQF-005 (ValidarDatos). Entre cuentas de distinta moneda la
    // tasa se obtiene después de validar y antes de abrir la transacción (RQF-003.1): sin tasa
    // no se registra nada.
    public static Movimiento Registrar(
      Sesion? sesion,
      string tipo,
      string? cuentaOrigen,
      string? cuentaDestino,
      decimal? importe,
      string? clave
    )
    {
      Autorizar(sesion, tipo, cuentaOrigen);
      CuentasValidadas cuentas = ValidarDatos(sesion!, tipo, cuentaOrigen, cuentaDestino, importe, clave, true);

      Movimiento m = new Movimiento
      {
        Tipo = tipo,
        CuentaOrigen = tipo == "DEPOSITO" ? sesion!.Codigo : cuentaOrigen ?? "",
        CuentaDestino = tipo == "DEPOSITO" ? cuentaOrigen ?? "" : cuentaDestino ?? "",
        Valor = (double)importe!.Value
      };

      return tipo switch
      {
        "DEPOSITO" => RegisterDeposito(m),
        "RETIRO" => RegisterRetiro(m),
        _ => Transferir(m, ConversionPara(cuentas.Cuenta, cuentas.Destino!, importe.Value))
      };
    }

    // revisado y aprobado por Marcos Escobar
    // cotizarTransferencia (ECUD3, alterno 11): mismas reglas que la transferencia salvo la
    // clave, y no escribe en la base. Con monedas iguales no pide tasa e informa el mismo importe.
    public static Cotizacion Cotizar(Sesion? sesion, string? cuentaOrigen, string? cuentaDestino, decimal? importe)
    {
      Autorizar(sesion, "TRANSFERENCIA", cuentaOrigen);
      CuentasValidadas cuentas = ValidarDatos(sesion!, "TRANSFERENCIA", cuentaOrigen, cuentaDestino, importe, null, false);

      string monedaOrigen = cuentas.Cuenta.Moneda;
      string monedaDestino = cuentas.Destino!.Moneda;
      return new Cotizacion(
        monedaOrigen,
        monedaDestino,
        Monedas.Redondear(importe!.Value, monedaOrigen),
        ConversionPara(cuentas.Cuenta, cuentas.Destino, importe.Value)
      );
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Validar Datos de la Operación (RQF-005, ECUD5), en este orden: importe; cuenta (u origen)
    /// existente y ACTIVO; sin decimales si está en JPY; clave si registra un empleado (retiro y
    /// transferencia); saldo (retiro y transferencia), y cuenta de destino (existe, ACTIVO y
    /// distinta). Lee sin bloquear: dentro de la transacción se vuelve a comprobar todo.
    /// </summary>
    public static CuentasValidadas ValidarDatos(
      Sesion sesion, string tipo, string? cuentaId, string? destinoId, decimal? importe, string? clave, bool conClave
    )
    {
      ValidarImporte(importe);

      Cuenta cuenta = CuentaValida(cuentaId, CUENTA_NO_EXISTE, CUENTA_INACTIVA);
      ValidarImporteEnMoneda(importe!.Value, cuenta.Moneda);

      // El empleado opera con la clave de la cuenta que le entrega el cliente.
      if (conClave && !sesion.EsCliente && tipo != "DEPOSITO")
        ValidarClaveCuenta(cuentaId, clave);

      if (tipo != "DEPOSITO" && importe.Value > (decimal)cuenta.Saldo)
        throw new Exception(SALDO_INSUFICIENTE);

      Cuenta? destino = null;
      if (tipo == "TRANSFERENCIA")
      {
        if (string.IsNullOrWhiteSpace(destinoId))
          throw new Exception(DESTINO_NO_EXISTE);
        if (destinoId == cuentaId)
          throw new Exception(CUENTAS_IGUALES);
        destino = CuentaValida(destinoId, DESTINO_NO_EXISTE, DESTINO_INACTIVO);
      }
      return new CuentasValidadas(cuenta, destino);
    }

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Conversión de una transferencia (RQF-003.1): null si las dos cuentas tienen la misma
    /// moneda. Si el importe acreditado redondea a cero (por ejemplo 0,01 RUB a USD), se rechaza
    /// con el mensaje del importe: el destino no puede recibir 0.
    /// </summary>
    internal static Conversion? ConversionPara(Cuenta origen, Cuenta destino, decimal importe)
    {
      if (origen.Moneda == destino.Moneda)
        return null;

      Conversion conversion = ConversionController.Calcular(
        importe, ConversionController.ObtenerTasa(origen.Moneda, destino.Moneda)
      );
      if (conversion.ImporteConvertido <= 0)
        throw new Exception(IMPORTE_INVALIDO);
      return conversion;
    }

    //revisado y aprovado por Marcos Escobar
    // El depósito solo lo hace un empleado; el cliente solo opera sobre la cuenta de su sesión.
    public static void Autorizar(Sesion? sesion, string tipo, string? cuentaOrigen)
    {
      if (sesion == null)
        throw new Exception(TOKEN_INVALIDO);
      if (sesion.EsCliente && (tipo == "DEPOSITO" || sesion.Codigo != cuentaOrigen))
        throw new Exception(NO_PERMITIDA);
    }

    //revisado y aprovado por Marcos Escobar
    // Consulta: el empleado ve cualquier cuenta y el cliente solo la suya. No exige cuenta activa.
    public static Cuenta GetCuentaConsultable(Sesion sesion, string? cuenta)
    {
      if (sesion.EsCliente && sesion.Codigo != cuenta)
        throw new Exception(NO_PERMITIDA);

      // revisado y aprobado por Marcos Escobar
      return BuscarCuenta(cuenta) ?? throw new Exception(CUENTA_NO_EXISTE);
    }

    // revisado y aprobado por Marcos Escobar
    // Lectura sin bloqueo: null si la cuenta no existe; un error de conexión es «Servicio no
    // disponible». También la usan los pagos con QR.
    public static Cuenta? BuscarCuenta(string? id)
    {
      if (string.IsNullOrWhiteSpace(id))
        return null;
      try
      {
        return cuentaRepo.GetCuenta(id);
      }
      catch (SqlException)
      {
        throw new Exception(LoginController.SERVICIO_NO_DISPONIBLE);
      }
      catch (Exception)
      {
        return null;
      }
    }

    // revisado y aprobado por Marcos Escobar
    internal static Cuenta CuentaValida(string? id, string noExiste, string inactiva)
    {
      Cuenta cuenta = BuscarCuenta(id) ?? throw new Exception(noExiste);
      if (!LoginController.EsActivo(cuenta.Estado))
        throw new Exception(inactiva);
      return cuenta;
    }

    //revisado y aprovado por Marcos Escobar
    public static void ValidarImporte(decimal? importe)
    {
      if (importe == null
          || importe <= 0
          || decimal.Round(importe.Value, 2) != importe.Value
          || decimal.Truncate(importe.Value) >= 10_000_000_000m)
        throw new Exception(IMPORTE_INVALIDO);
    }

    // revisado y aprobado por Marcos Escobar
    // ECUD5, alterno 7: una cuenta en JPY no admite importes con decimales.
    public static void ValidarImporteEnMoneda(decimal importe, string moneda)
    {
      if (Monedas.ExcedeDecimales(importe, moneda))
        throw new Exception(IMPORTE_JPY);
    }

    //revisado y aprovado por Marcos Escobar
    // La clave de la cuenta es la del perfil del titular (mismo ID que la cuenta).
    public static void ValidarClaveCuenta(string? cuenta, string? clave)
    {
      Perfil perfil;

      try
      {
        perfil = loginRepo.GetPerfilById(cuenta ?? "");
      }
      catch (SqlException)
      {
        throw new Exception(LoginController.SERVICIO_NO_DISPONIBLE);
      }
      catch (Exception)
      {
        throw new Exception(CUENTA_NO_EXISTE);
      }

      if (clave == null || !HashService.VerifyPassword(clave, perfil.PasswordHash))
        throw new Exception(CLAVE_INCORRECTA);
    }

    //revisado y aprovado por Marcos Escobar
    // Todo o nada: si algo falla se deshacen el saldo y el movimiento. Los errores de
    // base de datos no se muestran al usuario tal cual.
    private static Movimiento EnTransaccion(Func<SqlConnection, SqlTransaction, Movimiento> operacion)
    {
      // revisado y aprobado por Marcos Escobar: en las pruebas, transacción en memoria.
      if (DBConfig.TransaccionesPrueba != null)
        return DBConfig.TransaccionesPrueba.Ejecutar(operacion);

      try
      {
        using (SqlConnection connection = DBConfig.GetConnection())
        {
          connection.Open();

          using (SqlTransaction transaction = connection.BeginTransaction())
          {
            try
            {
              Movimiento registrado = operacion(connection, transaction);
              transaction.Commit();
              return registrado;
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
        throw new Exception(ERROR_REGISTRO);
      }
    }

    //revisado y aprovado por Marcos Escobar
    // revisado y aprobado por Marcos Escobar: internal para los pagos QR y los establecimientos.
    internal static Cuenta Bloquear(
      SqlConnection connection,
      SqlTransaction transaction,
      string? id,
      string noExiste,
      string inactiva
    )
    {
      Cuenta? cuenta = string.IsNullOrEmpty(id) ? null : cuentaRepo.GetCuentaParaActualizar(connection, transaction, id);

      if (cuenta == null)
        throw new Exception(noExiste);
      if (!LoginController.EsActivo(cuenta.Estado))
        throw new Exception(inactiva);

      return cuenta;
    }
  }
}
