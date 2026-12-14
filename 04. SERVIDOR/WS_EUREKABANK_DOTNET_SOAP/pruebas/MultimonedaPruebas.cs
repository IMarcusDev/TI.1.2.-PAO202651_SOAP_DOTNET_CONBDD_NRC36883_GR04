using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using static WS_EUREKABANK_DOTNET_SOAP.Pruebas.Prueba;

namespace WS_EUREKABANK_DOTNET_SOAP.Pruebas
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Mantenimiento multimoneda (RQF-003.1, RQF-005, ECUD3 y ECUD5): transferencias entre cuentas
  /// de distinta moneda, cotización y reglas de JPY, con el banco en memoria y tasas falsas.
  /// </summary>
  public static class MultimonedaPruebas
  {
    private const string USD = BancoEnMemoria.USD;
    private const string EUR = BancoEnMemoria.EUR;
    private const string JPY = BancoEnMemoria.JPY;
    private const string RUB = BancoEnMemoria.RUB;
    private const string USD_2 = BancoEnMemoria.USD_2;
    private static readonly Sesion EMPLEADO = new Sesion(Sesion.EMPLEADO, BancoEnMemoria.EMPLEADO);

    private static Sesion Cliente(string cuenta) => new Sesion(Sesion.CLIENTE, cuenta);

    private static Movimiento Transferir(Sesion sesion, string origen, string destino, decimal importe, string? clave = null) =>
      MovimientoController.Registrar(sesion, "TRANSFERENCIA", origen, destino, importe, clave);

    /// <summary>Cada prueba con su banco y sus tasas falsas.</summary>
    private static (string, Action) Caso(string nombre, Action<BancoEnMemoria, ProveedorFalso> prueba) => (nombre, () =>
    {
      using var banco = new BancoEnMemoria();
      ProveedorFalso tasas = BancoEnMemoria.Tasas();
      ConversionController.SetProveedor(tasas);
      prueba(banco, tasas);
    });

    private static void Cerca(double esperado, double obtenido) =>
      Verdadero(Math.Abs(esperado - obtenido) < 0.001, $"se esperaba {esperado} y se obtuvo {obtenido}");

    public static IEnumerable<(string, Action)> Todas()
    {
      // --- Transferencias con conversión

      yield return Caso("USD a EUR debita dólares y acredita euros", (banco, _) =>
      {
        Movimiento m = Transferir(Cliente(USD), USD, EUR, 20m);
        Cerca(460.00, banco.Saldo(USD));
        Cerca(284.50, banco.Saldo(EUR));
        Cerca(460.00, m.NuevoSaldo);
        Cerca(20.0, banco.Movimientos[0].Valor);
        Igual(1, banco.Conversiones.Count);
        Conversion c = banco.Conversiones[0];
        Igual("USD", c.MonedaOrigen);
        Igual("EUR", c.MonedaDestino);
        Igual(20.00m, c.ImporteOrigen);
        Igual(17.25m, c.ImporteConvertido);
        Igual(int.Parse(m.Id), c.IdMovimiento);
      });
      yield return Caso("EUR a JPY redondea el yen sin decimales", (banco, _) =>
      {
        // 10,55 × 174,47 = 1840,6585 → 1841 JPY
        Transferir(Cliente(EUR), EUR, JPY, 10.55m);
        Cerca(256.70, banco.Saldo(EUR));
        Cerca(31841, banco.Saldo(JPY));
        Igual(1841m, banco.Conversiones[0].ImporteConvertido);
      });
      yield return Caso("JPY a USD acredita dólares con dos decimales", (banco, _) =>
      {
        Transferir(Cliente(JPY), JPY, USD, 1000m);
        Cerca(29000, banco.Saldo(JPY));
        Cerca(486.40, banco.Saldo(USD));
        Igual(6.40m, banco.Conversiones[0].ImporteConvertido);
      });
      yield return Caso("misma moneda no convierte ni pide tasa", (banco, tasas) =>
      {
        Movimiento m = Transferir(Cliente(USD), USD, USD_2, 50m);
        Cerca(430.00, banco.Saldo(USD));
        Cerca(550.00, banco.Saldo(USD_2));
        Igual(null, m.Conversion);
        Igual(0, banco.Conversiones.Count);
        Igual(0, tasas.Llamadas);
      });
      yield return ("sin tasa no se registra nada", () =>
      {
        using var banco = new BancoEnMemoria();
        ConversionController.SetProveedor(ProveedorFalso.Falla("Connection refused"));
        Lanza(IProveedorTipoCambio.TASA_NO_DISPONIBLE, () => Transferir(Cliente(USD), USD, EUR, 20m));
        Cerca(480.00, banco.Saldo(USD));
        Cerca(267.25, banco.Saldo(EUR));
        Igual(0, banco.Movimientos.Count);
        Igual(0, banco.Conversiones.Count);
      });
      yield return Caso("un equivalente que redondea a cero se rechaza", (banco, _) =>
      {
        // 0,01 RUB × 0,012104 = 0,00012 USD → 0,00
        Lanza(MovimientoController.IMPORTE_INVALIDO, () => Transferir(Cliente(RUB), RUB, USD, 0.01m));
        Igual(0, banco.Movimientos.Count);
      });
      yield return Caso("la operación heredada también convierte", (banco, _) =>
      {
        Movimiento m = MovimientoController.RegisterTransferencia(new Movimiento
        {
          Tipo = "TRANSFERENCIA", CuentaOrigen = USD, CuentaDestino = EUR, Valor = 20
        });
        Cerca(460.00, banco.Saldo(USD));
        Cerca(284.50, banco.Saldo(EUR));
        Igual(17.25m, m.Conversion!.ImporteConvertido);
      });
      yield return Caso("el empleado transfiere con la clave de la cuenta", (banco, _) =>
      {
        Transferir(EMPLEADO, USD, EUR, 20m, "777777");
        Cerca(284.50, banco.Saldo(EUR));
      });

      // --- JPY sin decimales

      yield return Caso("JPY con decimales se rechaza en la transferencia", (banco, tasas) =>
      {
        Lanza(MovimientoController.IMPORTE_JPY, () => Transferir(Cliente(JPY), JPY, USD, 10.50m));
        Igual(0, tasas.Llamadas);
      });
      yield return Caso("JPY con decimales se rechaza en depósito y retiro", (banco, _) =>
      {
        Lanza(MovimientoController.IMPORTE_JPY,
          () => MovimientoController.Registrar(EMPLEADO, "DEPOSITO", JPY, null, 100.5m, null));
        Lanza(MovimientoController.IMPORTE_JPY,
          () => MovimientoController.Registrar(Cliente(JPY), "RETIRO", JPY, null, 0.10m, null));
        Cerca(30000, banco.Saldo(JPY));
      });
      yield return Caso("JPY entero con ceros decimales se acepta", (banco, _) =>
        Cerca(31000, MovimientoController.Registrar(EMPLEADO, "DEPOSITO", JPY, null, 1000.00m, null).NuevoSaldo));
      yield return Caso("la operación heredada rechaza JPY con decimales", (banco, _) =>
        Lanza(MovimientoController.IMPORTE_JPY, () => MovimientoController.RegisterRetiro(new Movimiento
        {
          Tipo = "RETIRO", CuentaOrigen = JPY, Valor = 0.5
        })));

      // --- Orden de validación (RQF-005)

      yield return Caso("la regla de JPY va antes que la clave", (banco, _) =>
        Lanza(MovimientoController.IMPORTE_JPY, () => Transferir(EMPLEADO, JPY, USD, 10.5m, "malaclave")));
      yield return Caso("la clave va antes que el saldo", (banco, _) =>
        Lanza(MovimientoController.CLAVE_INCORRECTA, () => Transferir(EMPLEADO, USD, EUR, 9999m, "000000")));
      yield return Caso("el saldo va antes que la cuenta destino", (banco, _) =>
        Lanza(MovimientoController.SALDO_INSUFICIENTE, () => Transferir(Cliente(USD), USD, "99999999", 9999m)));
      yield return Caso("una cuenta destino anulada se rechaza sin pedir tasa", (banco, tasas) =>
      {
        Lanza(MovimientoController.DESTINO_INACTIVO, () => Transferir(Cliente(USD), USD, BancoEnMemoria.ANULADA, 5m));
        Igual(0, tasas.Llamadas);
      });

      // --- cotizarTransferencia

      yield return Caso("cotizar con monedas distintas no escribe", (banco, _) =>
      {
        MovimientoController.Cotizacion c = MovimientoController.Cotizar(Cliente(USD), USD, EUR, 20m);
        Verdadero(c.ConConversion, "debía haber conversión");
        Igual("USD", c.MonedaOrigen);
        Igual("EUR", c.MonedaDestino);
        Igual(17.25m, c.ImporteConvertido);
        Cerca(480.00, banco.Saldo(USD));
        Igual(0, banco.Movimientos.Count);
        Igual(0, banco.Conversiones.Count);
        Igual(0, banco.Commits);
      });
      yield return Caso("cotizar con la misma moneda devuelve el mismo importe", (banco, tasas) =>
      {
        MovimientoController.Cotizacion c = MovimientoController.Cotizar(Cliente(USD), USD, USD_2, 50m);
        Verdadero(!c.ConConversion, "no debía haber conversión");
        Igual("USD", c.MonedaDestino);
        Igual(50m, c.ImporteConvertido);
        Igual(0, tasas.Llamadas);
      });
      yield return Caso("cotizar no pide clave al empleado", (banco, _) =>
        Igual(1841m, MovimientoController.Cotizar(EMPLEADO, EUR, JPY, 10.55m).ImporteConvertido));
      yield return Caso("cotizar aplica las mismas reglas", (banco, _) =>
      {
        Lanza(MovimientoController.TOKEN_INVALIDO, () => MovimientoController.Cotizar(null, USD, EUR, 1m));
        Lanza(MovimientoController.NO_PERMITIDA, () => MovimientoController.Cotizar(Cliente(USD), EUR, USD, 1m));
        Lanza(MovimientoController.SALDO_INSUFICIENTE, () => MovimientoController.Cotizar(Cliente(USD), USD, EUR, 480.01m));
        Lanza(MovimientoController.CUENTAS_IGUALES, () => MovimientoController.Cotizar(Cliente(USD), USD, USD, 1m));
      });
      yield return Caso("respuesta de la cotización", (banco, _) =>
      {
        CotizacionResponseDTO dto = CotizacionResponseDTO.Desde(MovimientoController.Cotizar(Cliente(USD), USD, EUR, 20m));
        Igual(EstadosEnum.OK, dto.Estado);
        Igual(MovimientoController.COTIZACION_OK, dto.Mensaje);
        Igual(true, dto.Conversion);
        Igual(0.8625m, dto.Tasa);
        Igual("2026-12-13", dto.FechaTasa);
        Igual(17.25m, dto.ImporteConvertido);

        CotizacionResponseDTO igual = CotizacionResponseDTO.Desde(MovimientoController.Cotizar(Cliente(USD), USD, USD_2, 50m));
        Igual(false, igual.Conversion);
        Igual(null, igual.Tasa);
        Igual(50m, igual.ImporteConvertido);
      });
      yield return Caso("la respuesta de la transferencia dice si hubo conversión", (banco, _) =>
      {
        MovimientoResponseDTO con = MovimientoResponseDTO.Desde(Transferir(Cliente(USD), USD, EUR, 20m), "ok");
        Igual(true, con.Conversion);
        Igual("USD", con.MonedaOrigen);
        Igual("EUR", con.MonedaDestino);
        Igual(17.25m, con.ImporteConvertido);
        MovimientoResponseDTO sin = MovimientoResponseDTO.Desde(Transferir(Cliente(USD), USD, USD_2, 5m), "ok");
        Igual(false, sin.Conversion);
        Igual(null, sin.MonedaDestino);
        MovimientoResponseDTO deposito = MovimientoResponseDTO.Desde(
          MovimientoController.Registrar(EMPLEADO, "DEPOSITO", USD, null, 5m, null), "ok");
        Igual(null, deposito.Conversion);
      });

      // --- consultarMovimientos desde las dos cuentas

      yield return Caso("el movimiento se ve en la moneda de cada cuenta", (banco, _) =>
      {
        Transferir(Cliente(USD), USD, EUR, 20m);
        MovimientoDTO desdeOrigen = MovimientoDTO.Desde(MovimientoController.GetMovimientosByUserId(USD)[0], USD);
        MovimientoDTO desdeDestino = MovimientoDTO.Desde(MovimientoController.GetMovimientosByUserId(EUR)[0], EUR);
        Igual("SALIDA", desdeOrigen.Accion);
        Igual(20.00m, desdeOrigen.Importe);
        Igual("INGRESO", desdeDestino.Accion);
        Igual(17.25m, desdeDestino.Importe);
        foreach (MovimientoDTO dto in new[] { desdeOrigen, desdeDestino })
        {
          Igual("USD", dto.MonedaOrigen);
          Igual("EUR", dto.MonedaDestino);
          Igual(20.00m, dto.ImporteOrigen);
          Igual(17.25m, dto.ImporteConvertido);
        }
      });

      // --- Monedas

      yield return ("Monedas: decimales, redondeo y moneda de cuenta", () =>
      {
        Igual(0, Monedas.Decimales(" jpy "));
        Igual(2, Monedas.Decimales("RUB"));
        Igual(1841m, Monedas.Redondear(1840.6585m, "JPY"));
        Igual(17.26m, Monedas.Redondear(17.255m, "EUR"));
        Verdadero(Monedas.ExcedeDecimales(10.5m, "JPY"), "JPY con decimales");
        Verdadero(!Monedas.ExcedeDecimales(10.00m, "JPY"), "JPY con ceros decimales");
        Verdadero(!Monedas.ExcedeDecimales(10.55m, "EUR"), "EUR con dos decimales");
        Igual("USD", Monedas.DeCuenta(null));
        Igual("EUR", Monedas.DeCuenta("eur"));
      });
    }
  }
}
