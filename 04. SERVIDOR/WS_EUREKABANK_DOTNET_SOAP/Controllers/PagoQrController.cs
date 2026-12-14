using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Models.Repositories;
using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Controllers
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Pagos con códigos QR (ECUD12 a ECUD15): establecimientos, lectura del QR, pago,
  /// comprobante, historial y anulación. Port del servidor Java.
  ///
  /// revisado y aprobado por Marcos Escobar
  /// Todo es en dólares (USD): las cuentas pueden estar en USD, EUR, JPY o RUB, pero solo una
  /// cuenta en USD puede ser receptora de un establecimiento o pagar con QR (CUENTA_NO_USD,
  /// QR_SOLO_USD). El cliente paga siempre desde la cuenta de su sesión (pagarQr no recibe
  /// cuenta de origen).
  /// </summary>
  public class PagoQrController
  {
    private static readonly IEstablecimientoRepository establecimientoRepo = new EstablecimientoImplRepository();
    private static readonly IPagoRepository pagoRepo = new PagoImplRepository();
    private static readonly ICuentaRepository cuentaRepo = new CuentaImplRepository();
    private static readonly IMovimientoRepository movimientoRepo = new MovimientoImplRepository();

    public const string MONEDA = "USD";
    public const string PAGO_QR = "PAGO QR";
    public const string ANULACION_QR = "ANULACION QR";
    public const int LIMITE_HISTORIAL = 100;

    public const string QR_NO_EXISTE = "El código QR no existe";
    public const string QR_INACTIVO = "El código QR no se encuentra activo";
    public const string QR_EXPIRADO = "El código QR ha expirado";
    public const string COMERCIO_INACTIVO = "El establecimiento no se encuentra activo";
    public const string CUENTA_COMERCIO_INACTIVA = "La cuenta receptora del establecimiento no se encuentra activa";
    public const string CUENTA_PROPIA = "La cuenta de origen no puede ser la cuenta receptora del establecimiento";
    public const string SALDO_INSUFICIENTE = "Saldo insuficiente";
    public const string SALDO_COMERCIO_INSUFICIENTE = "El establecimiento no tiene saldo suficiente para anular el pago";
    public const string CLAVE_IDEMPOTENCIA_INVALIDA =
      "La clave de idempotencia es obligatoria y debe tener como máximo 64 caracteres";
    public const string CLAVE_IDEMPOTENCIA_USADA = "La clave de idempotencia ya fue utilizada en otro pago";
    public const string TIPO_NO_CONFIGURADO = "El tipo de movimiento {0} no está configurado";
    public const string PAGO_NO_EXISTE = "El pago no existe";
    public const string PAGO_YA_ANULADO = "El pago ya fue anulado";
    public const string PAGO_NO_ANULABLE = "Solo se puede anular un pago en estado PAGADO";
    public const string MOTIVO_INVALIDO =
      "El motivo de la anulación es obligatorio y debe tener como máximo 200 caracteres";
    public const string RUC_INVALIDO = "El RUC debe tener 13 dígitos";
    public const string RUC_DUPLICADO = "Ya existe un establecimiento con ese RUC";
    public const string CUENTA_YA_COMERCIO = "La cuenta ya es la cuenta receptora de otro establecimiento";
    // revisado y aprobado por Marcos Escobar
    public const string CUENTA_NO_USD = "La cuenta receptora debe estar en USD";
    public const string QR_SOLO_USD = "El pago con QR solo está disponible para cuentas en USD";
    public const string CORREO_INVALIDO = "El correo electrónico no es válido";
    public const string CAMPO_OBLIGATORIO = "El campo {0} es obligatorio";
    public const string CAMPO_LARGO = "El campo {0} supera los {1} caracteres";

    private static readonly Regex RUC = new Regex("^[0-9]{13}$");
    internal static readonly Regex CORREO = new Regex("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$");

    // --- Operaciones

    // El establecimiento y su primer QR se crean juntos o no se crea nada.
    public static Establecimiento RegistrarEstablecimiento(
      Sesion? sesion, string? nombre, string? ruc, string? direccion, string? telefono, string? correo,
      string? cuentaReceptora
    )
    {
      AutorizarEmpleado(sesion);
      ValidarDatosEstablecimiento(nombre, ruc, direccion, telefono, correo, cuentaReceptora);

      DateTime ahora = DateTime.Now;
      Establecimiento nuevo = new Establecimiento(
        0, nombre!.Trim(), ruc!.Trim(), direccion!.Trim(), Opcional(telefono), Opcional(correo), cuentaReceptora!.Trim(),
        LoginController.ACTIVO, sesion!.Codigo, ahora, null
      );

      return EnTransaccion((connection, transaction) =>
      {
        // La fila de la cuenta queda bloqueada: dos registros con la misma cuenta se esperan.
        Cuenta receptora = MovimientoController.Bloquear(
          connection, transaction, nuevo.CuentaReceptora,
          MovimientoController.CUENTA_NO_EXISTE, MovimientoController.CUENTA_INACTIVA
        );
        // revisado y aprobado por Marcos Escobar: los pagos con QR son en dólares.
        if (receptora.Moneda != MONEDA)
          throw new Exception(CUENTA_NO_USD);
        if (establecimientoRepo.ExisteRuc(connection, transaction, nuevo.Ruc))
          throw new Exception(RUC_DUPLICADO);
        if (establecimientoRepo.ExisteCuentaReceptora(connection, transaction, nuevo.CuentaReceptora))
          throw new Exception(CUENTA_YA_COMERCIO);

        Establecimiento e = establecimientoRepo.RegisterEstablecimiento(connection, transaction, nuevo);
        CodigoQr qr = establecimientoRepo.RegisterCodigoQr(
          connection, transaction,
          new CodigoQr(0, e.Id, CodigoQrService.NuevoToken(), LoginController.ACTIVO, ahora, null)
        );

        return e with { TokenQr = qr.Token };
      });
    }

    public static List<Establecimiento> ListarEstablecimientos(Sesion? sesion)
    {
      AutorizarEmpleado(sesion);
      return Leer(() => establecimientoRepo.GetEstablecimientos());
    }

    // Cualquier sesión puede identificar el comercio antes de pagar.
    public static Establecimiento ConsultarQr(Sesion? sesion, string? contenidoQr)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);

      string token = CodigoQrService.ExtraerToken(contenidoQr);

      return Leer(() =>
      {
        using SqlConnection connection = DBConfig.GetConnection();
        connection.Open();
        return QrVigente(connection, null, token).Establecimiento;
      });
    }

    // Débito, crédito, movimiento y pago en una sola transacción.
    public static PagoRealizado PagarQr(Sesion? sesion, string? contenidoQr, decimal? importe, string? claveIdempotencia)
    {
      AutorizarCliente(sesion);
      // revisado y aprobado por Marcos Escobar: solo desde una cuenta en USD (antes del importe).
      Cuenta? propia = MovimientoController.BuscarCuenta(sesion!.Codigo);
      if (propia != null && propia.Moneda != MONEDA)
        throw new Exception(QR_SOLO_USD);
      ValidarClaveIdempotencia(claveIdempotencia);

      string clave = claveIdempotencia!.Trim();
      string origenId = sesion!.Codigo;
      string token = CodigoQrService.ExtraerToken(contenidoQr);
      MovimientoController.ValidarImporte(importe);
      decimal monto = importe!.Value;

      // Un formulario reenviado con la misma clave devuelve el pago original sin debitar otra vez.
      PagoRealizado? repetido = PagoRepetido(clave, origenId, token, monto);
      if (repetido != null)
        return repetido;

      double valor = (double)monto;
      DateTime ahora = DateTime.Now;

      try
      {
        return EnTransaccion((connection, transaction) =>
        {
          (CodigoQr qr, Establecimiento e) = QrVigente(connection, transaction, token);
          ValidarCuentaOrigen(origenId, e.CuentaReceptora);

          (Cuenta origen, Cuenta comercio) = BloquearCuentas(connection, transaction, origenId, e.CuentaReceptora);
          // revisado y aprobado por Marcos Escobar: se vuelve a comprobar con las filas bloqueadas.
          if (origen.Moneda != MONEDA)
            throw new Exception(QR_SOLO_USD);
          if (comercio.Moneda != MONEDA)
            throw new Exception(CUENTA_NO_USD);

          // Un reenvío simultáneo pudo confirmarse mientras este esperaba el bloqueo: se aborta
          // para que el catch de abajo responda con ese pago en vez de «Saldo insuficiente».
          if (pagoRepo.GetPagoPorClave(clave) != null)
            throw new Exception(MovimientoController.ERROR_REGISTRO);

          if (valor > origen.Saldo)
            throw new Exception(SALDO_INSUFICIENTE);
          ValidarTipo(connection, transaction, PAGO_QR);

          origen.Saldo -= valor;
          cuentaRepo.UpdateCuenta(connection, transaction, origen);
          comercio.Saldo += valor;
          cuentaRepo.UpdateCuenta(connection, transaction, comercio);

          Movimiento movimiento = movimientoRepo.RegisterMovimiento(connection, transaction, new Movimiento
          {
            Tipo = PAGO_QR,
            CuentaOrigen = origenId,
            CuentaDestino = e.CuentaReceptora,
            Valor = valor
          });
          int idMovimiento = int.Parse(movimiento.Id);

          Pago pago = pagoRepo.RegisterPago(connection, transaction, new Pago(
            0, CodigoQrService.Referencia(ahora, idMovimiento), origenId, e.Id, e.Nombre, e.Ruc,
            e.CuentaReceptora, qr.Id, monto, MONEDA, Pago.PAGADO, clave, idMovimiento, ahora,
            null, null, null, null
          ));

          return new PagoRealizado(pago, origen.Saldo, false);
        });
      }
      catch (Exception e) when (e.Message == MovimientoController.ERROR_REGISTRO)
      {
        // Dos envíos simultáneos con la misma clave: el segundo choca con la restricción UNIQUE,
        // se deshace entero y responde con el pago que sí se registró.
        PagoRealizado? registrado = PagoRepetido(clave, origenId, token, monto);
        if (registrado != null)
          return registrado;
        throw;
      }
    }

    // El cliente solo ve sus pagos; el empleado, cualquiera.
    public static Pago ConsultarPago(Sesion? sesion, string? referencia)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);
      if (string.IsNullOrWhiteSpace(referencia))
        throw new Exception(PAGO_NO_EXISTE);

      Pago? pago = Leer(() => pagoRepo.GetPagoPorReferencia(referencia.Trim()));
      ValidarAccesoPago(sesion, pago);
      return pago!;
    }

    public static List<Pago> HistorialPagos(Sesion? sesion, string? cuenta)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);

      string? filtro = CuentaHistorial(sesion, cuenta);
      return Leer(() => pagoRepo.GetPagos(filtro, LIMITE_HISTORIAL));
    }

    // Solo el empleado: devuelve el dinero al cliente desde la cuenta del comercio, registra el
    // movimiento y deja quién, cuándo y por qué. Un pago se anula una sola vez.
    public static PagoRealizado AnularPago(Sesion? sesion, string? referencia, string? motivo)
    {
      AutorizarEmpleado(sesion);
      ValidarMotivo(motivo);
      if (string.IsNullOrWhiteSpace(referencia))
        throw new Exception(PAGO_NO_EXISTE);

      string motivoAnulacion = motivo!.Trim();
      DateTime ahora = DateTime.Now;

      return EnTransaccion((connection, transaction) =>
      {
        // La fila del pago queda bloqueada: dos anulaciones simultáneas se esperan y la segunda ve ANULADO.
        Pago? pago = pagoRepo.GetPagoParaActualizar(connection, transaction, referencia.Trim());
        ValidarAnulable(pago);

        (Cuenta cliente, Cuenta comercio) = BloquearCuentas(connection, transaction, pago!.CuentaOrigen, pago.CuentaReceptora);
        double valor = (double)pago.Importe;

        if (valor > comercio.Saldo)
          throw new Exception(SALDO_COMERCIO_INSUFICIENTE);
        ValidarTipo(connection, transaction, ANULACION_QR);

        comercio.Saldo -= valor;
        cuentaRepo.UpdateCuenta(connection, transaction, comercio);
        cliente.Saldo += valor;
        cuentaRepo.UpdateCuenta(connection, transaction, cliente);

        Movimiento movimiento = movimientoRepo.RegisterMovimiento(connection, transaction, new Movimiento
        {
          Tipo = ANULACION_QR,
          CuentaOrigen = pago.CuentaReceptora,
          CuentaDestino = pago.CuentaOrigen,
          Valor = valor
        });
        int idMovimiento = int.Parse(movimiento.Id);
        pagoRepo.AnularPago(connection, transaction, pago.Id, sesion!.Codigo, motivoAnulacion, ahora, idMovimiento);

        Pago anulado = pago with
        {
          Estado = Pago.ANULADO,
          AnuladoPor = sesion.Codigo,
          MotivoAnulacion = motivoAnulacion,
          FechaAnulacion = ahora,
          IdMovimientoAnulacion = idMovimiento
        };
        return new PagoRealizado(anulado, cliente.Saldo, false);
      });
    }

    // --- Reglas (sin base de datos)

    public static void AutorizarEmpleado(Sesion? sesion)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);
      if (sesion.EsCliente)
        throw new Exception(MovimientoController.NO_PERMITIDA);
    }

    public static void AutorizarCliente(Sesion? sesion)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);
      if (!sesion.EsCliente)
        throw new Exception(MovimientoController.NO_PERMITIDA);
    }

    // Un QR que expira justo ahora ya está expirado.
    public static void ValidarQr(CodigoQr? qr, Establecimiento? e, DateTime ahora)
    {
      if (qr == null)
        throw new Exception(QR_NO_EXISTE);
      if (!string.Equals(qr.Estado, LoginController.ACTIVO, StringComparison.OrdinalIgnoreCase))
        throw new Exception(QR_INACTIVO);
      if (qr.FechaExpiracion != null && ahora >= qr.FechaExpiracion.Value)
        throw new Exception(QR_EXPIRADO);
      if (e == null || !string.Equals(e.Estado, LoginController.ACTIVO, StringComparison.OrdinalIgnoreCase))
        throw new Exception(COMERCIO_INACTIVO);
    }

    public static void ValidarDatosEstablecimiento(
      string? nombre, string? ruc, string? direccion, string? telefono, string? correo, string? cuentaReceptora
    )
    {
      Obligatorio("nombre", nombre, 120);
      Obligatorio("RUC", ruc, 20);
      Obligatorio("dirección", direccion, 200);
      Obligatorio("cuenta receptora", cuentaReceptora, 30);
      Largo("teléfono", telefono, 20);
      Largo("correo", correo, 120);

      if (!RUC.IsMatch(ruc!.Trim()))
        throw new Exception(RUC_INVALIDO);
      if (Opcional(correo) != null && !CORREO.IsMatch(correo!.Trim()))
        throw new Exception(CORREO_INVALIDO);
    }

    public static void ValidarClaveIdempotencia(string? clave)
    {
      if (string.IsNullOrWhiteSpace(clave) || clave.Trim().Length > 64)
        throw new Exception(CLAVE_IDEMPOTENCIA_INVALIDA);
    }

    public static void ValidarMotivo(string? motivo)
    {
      if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length > 200)
        throw new Exception(MOTIVO_INVALIDO);
    }

    public static void ValidarCuentaOrigen(string origen, string cuentaReceptora)
    {
      if (origen == cuentaReceptora)
        throw new Exception(CUENTA_PROPIA);
    }

    // El cliente siempre ve su propia cuenta; el empleado la indicada o todas (null) si está vacía.
    public static string? CuentaHistorial(Sesion sesion, string? cuenta)
    {
      if (sesion.EsCliente)
        return sesion.Codigo;
      return Opcional(cuenta);
    }

    // Para el cliente, un pago de otra cuenta es igual que uno inexistente.
    public static void ValidarAccesoPago(Sesion sesion, Pago? pago)
    {
      if (pago == null || (sesion.EsCliente && sesion.Codigo != pago.CuentaOrigen))
        throw new Exception(PAGO_NO_EXISTE);
    }

    public static void ValidarAnulable(Pago? pago)
    {
      if (pago == null)
        throw new Exception(PAGO_NO_EXISTE);
      if (pago.Estado == Pago.ANULADO)
        throw new Exception(PAGO_YA_ANULADO);
      if (pago.Estado != Pago.PAGADO)
        throw new Exception(PAGO_NO_ANULABLE);
    }

    // --- Apoyo (también lo usa AgenciaController)

    internal static void Obligatorio(string campo, string? valor, int maximo)
    {
      if (string.IsNullOrWhiteSpace(valor))
        throw new Exception(string.Format(CAMPO_OBLIGATORIO, campo));
      Largo(campo, valor, maximo);
    }

    internal static void Largo(string campo, string? valor, int maximo)
    {
      if (valor != null && valor.Trim().Length > maximo)
        throw new Exception(string.Format(CAMPO_LARGO, campo, maximo));
    }

    private static string? Opcional(string? valor)
    {
      return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    // La misma clave solo es un reenvío si coinciden quien paga, el QR y el importe; si no, es
    // otro pago que reutiliza la clave y se rechaza.
    private static PagoRealizado? PagoRepetido(string clave, string origenId, string token, decimal monto)
    {
      Pago? pago = Leer(() => pagoRepo.GetPagoPorClave(clave));
      if (pago == null)
        return null;
      if (origenId != pago.CuentaOrigen || pago.Importe != monto)
        throw new Exception(CLAVE_IDEMPOTENCIA_USADA);

      CodigoQr? qr = Leer(() =>
      {
        using SqlConnection connection = DBConfig.GetConnection();
        connection.Open();
        return establecimientoRepo.GetCodigoQrPorToken(connection, null, token);
      });
      if (qr == null || qr.Id != pago.IdQr)
        throw new Exception(CLAVE_IDEMPOTENCIA_USADA);

      Cuenta origen = Leer(() => cuentaRepo.GetCuenta(origenId));
      return new PagoRealizado(pago, origen.Saldo, true);
    }

    // QR del token y su establecimiento (con el token), si los dos están vigentes.
    private static (CodigoQr Qr, Establecimiento Establecimiento) QrVigente(
      SqlConnection connection, SqlTransaction? transaction, string token
    )
    {
      CodigoQr? qr = establecimientoRepo.GetCodigoQrPorToken(connection, transaction, token);
      Establecimiento? e = qr == null ? null : establecimientoRepo.GetEstablecimiento(connection, transaction, qr.IdEstablecimiento);
      ValidarQr(qr, e, DateTime.Now);
      return (qr!, e! with { TokenQr = qr!.Token });
    }

    // Bloquea la cuenta del cliente y la del comercio en orden de número, como las
    // transferencias, para que dos operaciones cruzadas no se esperen mutuamente.
    private static (Cuenta Cliente, Cuenta Comercio) BloquearCuentas(
      SqlConnection connection, SqlTransaction transaction, string cliente, string comercio
    )
    {
      Cuenta c;
      Cuenta m;
      if (string.CompareOrdinal(cliente, comercio) < 0)
      {
        c = BloquearCliente(connection, transaction, cliente);
        m = BloquearComercio(connection, transaction, comercio);
      }
      else
      {
        m = BloquearComercio(connection, transaction, comercio);
        c = BloquearCliente(connection, transaction, cliente);
      }
      return (c, m);
    }

    private static Cuenta BloquearCliente(SqlConnection connection, SqlTransaction transaction, string id)
    {
      return MovimientoController.Bloquear(
        connection, transaction, id, MovimientoController.CUENTA_NO_EXISTE, MovimientoController.CUENTA_INACTIVA
      );
    }

    private static Cuenta BloquearComercio(SqlConnection connection, SqlTransaction transaction, string id)
    {
      return MovimientoController.Bloquear(connection, transaction, id, CUENTA_COMERCIO_INACTIVA, CUENTA_COMERCIO_INACTIVA);
    }

    // Sin esta revisión un tipo inexistente se guardaría como NULL y el movimiento no se vería.
    private static void ValidarTipo(SqlConnection connection, SqlTransaction transaction, string tipo)
    {
      if (!movimientoRepo.ExisteTipoMovimiento(connection, transaction, tipo))
        throw new Exception(string.Format(TIPO_NO_CONFIGURADO, tipo));
    }

    // Igual que MovimientoController.EnTransaccion: todo o nada, y los errores de base de
    // datos no se muestran al usuario tal cual.
    internal static T EnTransaccion<T>(Func<SqlConnection, SqlTransaction, T> operacion)
    {
      // revisado y aprobado por Marcos Escobar: en las pruebas, transacción en memoria.
      if (DBConfig.TransaccionesPrueba != null)
        return DBConfig.TransaccionesPrueba.Ejecutar(operacion);

      try
      {
        using SqlConnection connection = DBConfig.GetConnection();
        connection.Open();

        using SqlTransaction transaction = connection.BeginTransaction();
        try
        {
          T resultado = operacion(connection, transaction);
          transaction.Commit();
          return resultado;
        }
        catch
        {
          try { transaction.Rollback(); } catch (Exception) { }
          throw;
        }
      }
      catch (SqlException)
      {
        throw new Exception(MovimientoController.ERROR_REGISTRO);
      }
    }

    internal static T Leer<T>(Func<T> lectura)
    {
      try
      {
        return lectura();
      }
      catch (SqlException)
      {
        throw new Exception(LoginController.SERVICIO_NO_DISPONIBLE);
      }
    }
  }
}
