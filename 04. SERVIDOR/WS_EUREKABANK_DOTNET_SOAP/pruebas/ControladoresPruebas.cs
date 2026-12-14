using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using static WS_EUREKABANK_DOTNET_SOAP.Pruebas.Prueba;

namespace WS_EUREKABANK_DOTNET_SOAP.Pruebas
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Reglas de conversión que se revisan antes de tocar la base.</summary>
  public static class ConversionPruebas
  {
    private static readonly Sesion CLIENTE = new Sesion(Sesion.CLIENTE, "00100001");
    private static readonly Sesion EMPLEADO = new Sesion(Sesion.EMPLEADO, "cajero");
    private const string NO_ADMITIDA = IProveedorTipoCambio.MONEDA_NO_ADMITIDA;
    private const string NO_DISPONIBLE = IProveedorTipoCambio.TASA_NO_DISPONIBLE;

    public static IEnumerable<(string, Action)> Todas()
    {
      // revisado y aprobado por Marcos Escobar: USD y RUB se agregan con el mantenimiento multimoneda.
      yield return ("lista las 10 monedas en orden", () =>
      {
        Igual("USD,EUR,GBP,JPY,CAD,MXN,BRL,CHF,CNY,RUB", string.Join(",", ConversionController.ListarMonedas().Select(m => m.Key)));
        Igual("Dólar estadounidense", ConversionController.ListarMonedas()[0].Value);
        Igual("Yen japonés", ConversionController.ListarMonedas()[3].Value);
        Igual("Rublo ruso", ConversionController.ListarMonedas()[9].Value);
      });
      yield return ("valida la moneda sin importar mayúsculas ni espacios", () =>
        Igual("EUR", ConversionController.ValidarMoneda(" eur ")));
      yield return ("una moneda fuera de la lista o vacía no se admite", () =>
      {
        Lanza(NO_ADMITIDA, () => ConversionController.ValidarMoneda("XYZ"));
        Lanza(NO_ADMITIDA, () => ConversionController.ValidarMoneda(null));
      });
      yield return ("el importe puede ser igual al saldo pero no mayor", () =>
      {
        NoLanza(() => ConversionController.ValidarSaldo(500m, 500m));
        Lanza(ConversionController.IMPORTE_SUPERA_SALDO, () => ConversionController.ValidarSaldo(500.01m, 500m));
      });
      yield return ("calcula y redondea a dos decimales (mitad hacia arriba)", () =>
      {
        var tasa = new TasaCambio("USD", "EUR", 0.92404m, new DateOnly(2026, 12, 12), "Frankfurter");
        Conversion c = ConversionController.Calcular(20m, tasa);
        Igual(18.48m, c.ImporteConvertido);
        Igual("USD", c.MonedaOrigen);
        Igual("EUR", c.MonedaDestino);
      });
      // revisado y aprobado por Marcos Escobar: el equivalente lleva los decimales de la moneda de destino.
      yield return ("el yen se redondea sin decimales", () =>
        Igual(1694m, ConversionController.Calcular(10.50m, new TasaCambio("USD", "JPY", 161.35m, new DateOnly(2026, 12, 12), "Frankfurter")).ImporteConvertido));
      yield return ("desde yen el importe de origen no lleva decimales", () =>
      {
        Conversion c = ConversionController.Calcular(1000m, new TasaCambio("JPY", "USD", 0.0064m, new DateOnly(2026, 12, 12), "Frankfurter"));
        Igual("JPY", c.MonedaOrigen);
        Igual(1000m, c.ImporteOrigen);
        Igual(6.40m, c.ImporteConvertido);
      });
      yield return ("la tasa se redondea a ocho decimales", () =>
        Igual(0.01210412m, ConversionController.Calcular(100m, new TasaCambio("RUB", "USD", 0.0121041234567m, new DateOnly(2026, 12, 12), "Frankfurter")).Tasa));
      yield return ("la tasa viene del proveedor inyectado", () =>
      {
        var falso = ProveedorFalso.Fijo(1.25m);
        ConversionController.SetProveedor(falso);
        Igual(1.25m, ConversionController.ObtenerTasa("USD", "GBP").Tasa);
        Igual(1, falso.Llamadas);
      });
      yield return ("cualquier falla del proveedor es el mensaje del ECUD11", () =>
      {
        ConversionController.SetProveedor(ProveedorFalso.Falla("Connection refused"));
        Lanza(NO_DISPONIBLE, () => ConversionController.ObtenerTasa("USD", "EUR"));
      });
      yield return ("«Moneda no admitida» del proveedor se conserva", () =>
      {
        ConversionController.SetProveedor(ProveedorFalso.Falla(NO_ADMITIDA));
        Lanza(NO_ADMITIDA, () => ConversionController.ObtenerTasa("USD", "EUR"));
      });
      yield return ("una tasa nula o cero no se usa", () =>
      {
        ConversionController.SetProveedor(new ProveedorFalso((_, _) => null!));
        Lanza(NO_DISPONIBLE, () => ConversionController.ObtenerTasa("USD", "EUR"));
        ConversionController.SetProveedor(ProveedorFalso.Fijo(0m));
        Lanza(NO_DISPONIBLE, () => ConversionController.ObtenerTasa("USD", "EUR"));
      });
      yield return ("convertirMonto sin sesión", () =>
        Lanza(MovimientoController.TOKEN_INVALIDO, () => ConversionController.ConvertirMonto(null, "00100001", 10m, "EUR")));
      yield return ("convertirMonto: el cliente solo convierte desde su cuenta", () =>
        Lanza(MovimientoController.NO_PERMITIDA, () => ConversionController.ConvertirMonto(CLIENTE, "00100002", 10m, "EUR")));
      yield return ("convertirMonto: importe inválido antes de consultar la cuenta", () =>
      {
        Lanza(MovimientoController.IMPORTE_INVALIDO, () => ConversionController.ConvertirMonto(CLIENTE, "00100001", 0m, "EUR"));
        Lanza(MovimientoController.IMPORTE_INVALIDO, () => ConversionController.ConvertirMonto(EMPLEADO, "00100001", 1.005m, "EUR"));
      });
      // revisado y aprobado por Marcos Escobar: convertirMonto con la moneda de la cuenta (banco en memoria).
      yield return ("convertirMonto: la moneda destino debe ser distinta de la de la cuenta", () =>
      {
        using var banco = new BancoEnMemoria();
        var falso = ProveedorFalso.Fijo(0.9m);
        ConversionController.SetProveedor(falso);
        Lanza(ConversionController.MONEDA_IGUAL,
          () => ConversionController.ConvertirMonto(new Sesion(Sesion.CLIENTE, BancoEnMemoria.EUR), BancoEnMemoria.EUR, 10m, "eur"));
        Igual(0, falso.Llamadas);
      });
      yield return ("convertirMonto: convierte desde la moneda de la cuenta", () =>
      {
        using var banco = new BancoEnMemoria();
        ConversionController.SetProveedor(BancoEnMemoria.Tasas());
        var r = ConversionController.ConvertirMonto(new Sesion(Sesion.CLIENTE, BancoEnMemoria.EUR), BancoEnMemoria.EUR, 10.55m, "JPY");
        Igual("EUR", r.Conversion.MonedaOrigen);
        Igual("JPY", r.Conversion.MonedaDestino);
        Igual(1841m, r.Conversion.ImporteConvertido);
        Igual(256.70m, r.SaldoRestante);
      });
      yield return ("convertirMonto: JPY con decimales se rechaza", () =>
      {
        using var banco = new BancoEnMemoria();
        Lanza(MovimientoController.IMPORTE_JPY, () => ConversionController.ConvertirMonto(EMPLEADO, BancoEnMemoria.JPY, 100.5m, "USD"));
      });
      yield return ("convertirMonto: saldo antes de la tasa y moneda antes del saldo", () =>
      {
        using var banco = new BancoEnMemoria();
        var falso = ProveedorFalso.Fijo(0.9m);
        ConversionController.SetProveedor(falso);
        Lanza(ConversionController.IMPORTE_SUPERA_SALDO, () => ConversionController.ConvertirMonto(EMPLEADO, BancoEnMemoria.USD, 480.01m, "EUR"));
        Lanza(NO_ADMITIDA, () => ConversionController.ConvertirMonto(EMPLEADO, BancoEnMemoria.USD, 9999m, "XYZ"));
        Igual(0, falso.Llamadas);
      });
    }
  }

  // revisado y aprobado por Marcos Escobar
  public static class MovimientoDTOPruebas
  {
    private static Movimiento Fila(string tipo, string origen, string destino) => new Movimiento
    {
      Id = "9",
      Tipo = tipo,
      CuentaOrigen = origen,
      CuentaDestino = destino,
      Valor = 20,
      Fecha = new DateTime(2026, 12, 12, 11, 52, 27)
    };

    public static IEnumerable<(string, Action)> Todas()
    {
      yield return ("una transferencia con conversión muestra moneda, equivalente, tasa y fecha", () =>
      {
        Movimiento m = Fila("TRANSFERENCIA", "00100001", "00100002");
        m.Conversion = new Conversion
        {
          MonedaDestino = "EUR",
          Tasa = 0.92404m,
          ImporteOrigen = 20m,
          ImporteConvertido = 18.48m,
          FechaTasa = new DateOnly(2026, 12, 12)
        };
        MovimientoDTO dto = MovimientoDTO.Desde(m, "00100001");
        Igual("Transferencia", dto.TipoMovimiento);
        Igual("EUR", dto.MonedaDestino);
        Igual(18.48m, dto.ImporteConvertido);
        Igual(0.92404m, dto.Tasa);
        Igual("2026-12-12", dto.FechaTasa);
      });
      yield return ("una transferencia sin conversión no trae esos campos", () =>
      {
        MovimientoDTO dto = MovimientoDTO.Desde(Fila("TRANSFERENCIA", "00100001", "00100002"), "00100002");
        Igual("INGRESO", dto.Accion);
        Igual("00100001", dto.CuentaReferencia);
        Igual(null, dto.MonedaDestino);
        Igual(null, dto.ImporteConvertido);
      });
      yield return ("un pago QR es salida con el establecimiento como referencia", () =>
      {
        Movimiento m = Fila("PAGO QR", "00100001", "00100002");
        m.Establecimiento = "Supermercado TuMonster";
        MovimientoDTO dto = MovimientoDTO.Desde(m, "00100001");
        Igual("Pago QR", dto.TipoMovimiento);
        Igual("SALIDA", dto.Accion);
        Igual("Supermercado TuMonster", dto.CuentaReferencia);
      });
      yield return ("la anulación de un pago QR es ingreso para el cliente", () =>
      {
        Movimiento m = Fila("ANULACION QR", "00100002", "00100001");
        m.Establecimiento = "Supermercado TuMonster";
        MovimientoDTO dto = MovimientoDTO.Desde(m, "00100001");
        Igual("Anulación pago QR", dto.TipoMovimiento);
        Igual("INGRESO", dto.Accion);
        Igual("Supermercado TuMonster", dto.CuentaReferencia);
      });
      yield return ("un pago QR sin establecimiento conocido muestra la cuenta", () =>
        Igual("00100002", MovimientoDTO.Desde(Fila("PAGO QR", "00100001", "00100002"), "00100001").CuentaReferencia));
    }
  }

  // revisado y aprobado por Marcos Escobar
  public static class AgenciaPruebas
  {
    private static Agencia Ag(string codigo, string estado, decimal? lat, decimal? lon) => new Agencia(
      1, codigo, "Agencia", "Dirección", "Quito", "Pichincha", null, null, lat, lon, null, null, estado, "cajero", null
    );

    private static void Datos(string? codigo = "AGE001", string? nombre = "Matriz", string? correo = null,
      decimal? lat = -0.1807m, decimal? lon = -78.4678m)
    {
      AgenciaController.ValidarDatosAgencia(codigo, nombre, "Av. Amazonas", "Quito", "Pichincha", null, correo, lat, lon, null, null);
    }

    public static IEnumerable<(string, Action)> Todas()
    {
      yield return ("el código se normaliza a AGE y 3 dígitos", () =>
      {
        Igual("AGE007", AgenciaController.NormalizarCodigo(" age007 "));
        Lanza(AgenciaController.CODIGO_INVALIDO, () => AgenciaController.NormalizarCodigo("AG007"));
        Lanza(AgenciaController.CODIGO_INVALIDO, () => AgenciaController.NormalizarCodigo("AGE0071"));
        Lanza("El campo código es obligatorio", () => AgenciaController.NormalizarCodigo(""));
      });
      yield return ("el estado es ACTIVA o INACTIVA", () =>
      {
        Igual("INACTIVA", AgenciaController.NormalizarEstado("inactiva"));
        Lanza(AgenciaController.ESTADO_INVALIDO, () => AgenciaController.NormalizarEstado("ACTIVO"));
      });
      yield return ("coordenadas fuera de rango o 0, 0", () =>
      {
        Lanza(AgenciaController.LATITUD_INVALIDA, () => Datos(lat: 90.5m));
        Lanza(AgenciaController.LONGITUD_INVALIDA, () => Datos(lon: -180.1m));
        Lanza(AgenciaController.COORDENADAS_CERO, () => Datos(lat: 0m, lon: 0m));
        Lanza("El campo latitud es obligatorio", () => Datos(lat: null));
      });
      yield return ("como máximo 7 decimales; los ceros a la derecha no cuentan", () =>
      {
        NoLanza(() => Datos(lat: -0.1807123m, lon: -78.46780000000m));
        Lanza("La latitud admite como máximo 7 decimales", () => Datos(lat: -0.18071234m));
      });
      yield return ("nombre obligatorio, correo válido y largos máximos", () =>
      {
        NoLanza(() => Datos());
        Lanza("El campo nombre es obligatorio", () => Datos(nombre: " "));
        Lanza("El campo nombre supera los 100 caracteres", () => Datos(nombre: new string('a', 101)));
        Lanza(PagoQrController.CORREO_INVALIDO, () => Datos(correo: "correo@sin-punto"));
      });
      yield return ("el mapa solo recibe agencias activas con coordenadas válidas", () =>
      {
        var registro = new List<string>();
        AgenciaController.Log = registro.Add;
        List<Agencia> visibles = AgenciaController.AgenciasVisibles(new List<Agencia>
        {
          Ag("AGE001", Agencia.ACTIVA, -0.18m, -78.46m),
          Ag("AGE002", Agencia.INACTIVA, -0.20m, -78.50m),
          Ag("AGE003", Agencia.ACTIVA, 0m, 0m),
          Ag("AGE004", Agencia.ACTIVA, null, -78.5m)
        });
        AgenciaController.Log = null;
        Igual("AGE001", string.Join(",", visibles.Select(a => a.Codigo)));
        Igual(2, registro.Count);
        Verdadero(registro[0].Contains("AGE003") && !registro[0].Contains("0, 0"), "el log solo lleva el código");
      });
      yield return ("solo el empleado administra agencias", () =>
      {
        Lanza(MovimientoController.TOKEN_INVALIDO, () => AgenciaController.ListarAgencias(null));
        Lanza(MovimientoController.NO_PERMITIDA, () => AgenciaController.ListarAgencias(new Sesion(Sesion.CLIENTE, "00100001")));
        Lanza(MovimientoController.NO_PERMITIDA,
          () => AgenciaController.CambiarEstadoAgencia(new Sesion(Sesion.CLIENTE, "00100001"), "AGE001", "INACTIVA"));
      });
    }
  }

  // revisado y aprobado por Marcos Escobar
  public static class PagoQrPruebas
  {
    private static readonly Sesion CLIENTE = new Sesion(Sesion.CLIENTE, "00100001");
    private static readonly Sesion EMPLEADO = new Sesion(Sesion.EMPLEADO, "cajero");
    private static readonly DateTime AHORA = new DateTime(2026, 12, 12, 12, 0, 0);

    private static CodigoQr Qr(string estado = "ACTIVO", DateTime? expira = null) =>
      new CodigoQr(1, 1, "a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0", estado, AHORA.AddDays(-1), expira);

    private static Establecimiento Comercio(string estado = "ACTIVO") =>
      new Establecimiento(1, "Supermercado TuMonster", "1790012345001", "Av. Monstruo", null, null, "00100002", estado, "cajero", AHORA, null);

    private static Pago Pago(string estado, string cuenta = "00100001") => new Pago(
      1, "PQR-20261212-00000009", cuenta, 1, "Supermercado TuMonster", "1790012345001", "00100002", 1, 10m, "USD",
      estado, "clave-1", 9, AHORA, null, null, null, null
    );

    public static IEnumerable<(string, Action)> Todas()
    {
      yield return ("perfiles: el empleado administra y el cliente paga", () =>
      {
        Lanza(MovimientoController.TOKEN_INVALIDO, () => PagoQrController.AutorizarEmpleado(null));
        Lanza(MovimientoController.NO_PERMITIDA, () => PagoQrController.AutorizarEmpleado(CLIENTE));
        Lanza(MovimientoController.NO_PERMITIDA, () => PagoQrController.AutorizarCliente(EMPLEADO));
        Lanza(MovimientoController.NO_PERMITIDA, () => PagoQrController.PagarQr(EMPLEADO, "x", 1m, "k"));
      });
      yield return ("QR vigente y establecimiento activo", () =>
      {
        NoLanza(() => PagoQrController.ValidarQr(Qr(), Comercio(), AHORA));
        NoLanza(() => PagoQrController.ValidarQr(Qr(expira: AHORA.AddSeconds(1)), Comercio(), AHORA));
      });
      yield return ("QR inexistente, inactivo, expirado (también justo ahora) o comercio inactivo", () =>
      {
        Lanza(PagoQrController.QR_NO_EXISTE, () => PagoQrController.ValidarQr(null, null, AHORA));
        Lanza(PagoQrController.QR_INACTIVO, () => PagoQrController.ValidarQr(Qr("INACTIVO"), Comercio(), AHORA));
        Lanza(PagoQrController.QR_EXPIRADO, () => PagoQrController.ValidarQr(Qr(expira: AHORA), Comercio(), AHORA));
        Lanza(PagoQrController.COMERCIO_INACTIVO, () => PagoQrController.ValidarQr(Qr(), Comercio("INACTIVO"), AHORA));
      });
      yield return ("datos del establecimiento: RUC de 13 dígitos y correo válido", () =>
      {
        NoLanza(() => PagoQrController.ValidarDatosEstablecimiento("Tienda", "1790012345001", "Av. 1", null, "a@b.ec", "00100002"));
        Lanza(PagoQrController.RUC_INVALIDO,
          () => PagoQrController.ValidarDatosEstablecimiento("Tienda", "179001234500", "Av. 1", null, null, "00100002"));
        Lanza(PagoQrController.CORREO_INVALIDO,
          () => PagoQrController.ValidarDatosEstablecimiento("Tienda", "1790012345001", "Av. 1", null, "a@b", "00100002"));
        Lanza("El campo cuenta receptora es obligatorio",
          () => PagoQrController.ValidarDatosEstablecimiento("Tienda", "1790012345001", "Av. 1", null, null, null));
      });
      yield return ("clave de idempotencia y motivo de anulación", () =>
      {
        Lanza(PagoQrController.CLAVE_IDEMPOTENCIA_INVALIDA, () => PagoQrController.ValidarClaveIdempotencia(" "));
        Lanza(PagoQrController.CLAVE_IDEMPOTENCIA_INVALIDA, () => PagoQrController.ValidarClaveIdempotencia(new string('k', 65)));
        NoLanza(() => PagoQrController.ValidarClaveIdempotencia(new string('k', 64)));
        Lanza(PagoQrController.MOTIVO_INVALIDO, () => PagoQrController.ValidarMotivo(new string('m', 201)));
        Lanza(PagoQrController.MOTIVO_INVALIDO, () => PagoQrController.ValidarMotivo(null));
      });
      yield return ("el pago con QR de formato inválido no llega a la base", () =>
      {
        // revisado y aprobado por Marcos Escobar: la moneda de la cuenta se lee antes (banco en memoria).
        using var banco = new BancoEnMemoria();
        Lanza(CodigoQrService.FORMATO_INVALIDO, () => PagoQrController.PagarQr(CLIENTE, "hola", 10m, "clave-1"));
      });
      // revisado y aprobado por Marcos Escobar: solo USD (mantenimiento multimoneda).
      yield return ("el pago con QR desde una cuenta en EUR se rechaza", () =>
      {
        using var banco = new BancoEnMemoria();
        Lanza(PagoQrController.QR_SOLO_USD, () => PagoQrController.PagarQr(
          new Sesion(Sesion.CLIENTE, BancoEnMemoria.EUR), "EUREKABANK|PAY|a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0", 5m, "clave-eur"));
      });
      yield return ("la regla de USD va antes que el importe", () =>
      {
        using var banco = new BancoEnMemoria();
        Lanza(PagoQrController.QR_SOLO_USD, () => PagoQrController.PagarQr(
          new Sesion(Sesion.CLIENTE, BancoEnMemoria.JPY), "EUREKABANK|PAY|a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0", -1m, null));
      });
      yield return ("un establecimiento con cuenta receptora en EUR se rechaza", () =>
      {
        using var banco = new BancoEnMemoria();
        Lanza(PagoQrController.CUENTA_NO_USD, () => PagoQrController.RegistrarEstablecimiento(
          EMPLEADO, "Panadería Monstruo", "1790012345999", "Sangolquí", null, null, BancoEnMemoria.EUR));
        Igual(1, banco.Rollbacks);
      });
      yield return ("no se paga a la propia cuenta", () =>
        Lanza(PagoQrController.CUENTA_PROPIA, () => PagoQrController.ValidarCuentaOrigen("00100002", "00100002")));
      yield return ("historial: el cliente ve su cuenta; el empleado la indicada o todas", () =>
      {
        Igual("00100001", PagoQrController.CuentaHistorial(CLIENTE, "00100002"));
        Igual("00100002", PagoQrController.CuentaHistorial(EMPLEADO, " 00100002 "));
        Igual(null, PagoQrController.CuentaHistorial(EMPLEADO, ""));
      });
      yield return ("un pago ajeno es, para el cliente, un pago inexistente", () =>
      {
        Lanza(PagoQrController.PAGO_NO_EXISTE, () => PagoQrController.ValidarAccesoPago(CLIENTE, Pago("PAGADO", "00100004")));
        NoLanza(() => PagoQrController.ValidarAccesoPago(EMPLEADO, Pago("PAGADO", "00100004")));
        Lanza(PagoQrController.PAGO_NO_EXISTE, () => PagoQrController.ValidarAccesoPago(EMPLEADO, null));
      });
      yield return ("solo se anula un pago PAGADO, una sola vez", () =>
      {
        NoLanza(() => PagoQrController.ValidarAnulable(Pago("PAGADO")));
        Lanza(PagoQrController.PAGO_YA_ANULADO, () => PagoQrController.ValidarAnulable(Pago("ANULADO")));
        Lanza(PagoQrController.PAGO_NO_EXISTE, () => PagoQrController.ValidarAnulable(null));
      });
    }
  }
}
