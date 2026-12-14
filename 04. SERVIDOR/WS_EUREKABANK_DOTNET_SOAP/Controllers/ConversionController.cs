using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Controllers
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Convertir Monto (RQF-010, ECUD10) y Obtener Tipo de Cambio (RQF-011, ECUD11). Solo
  /// calcula: no escribe en la base. La transferencia entre cuentas de distinta moneda usa las
  /// mismas reglas desde MovimientoController. Desde el mantenimiento multimoneda la moneda de
  /// origen es la de la cuenta y la tasa se pide por par.
  /// </summary>
  public class ConversionController
  {
    public const string MONEDAS_OK = "Consulta de monedas exitosa";
    public const string CONVERSION_OK = "Conversión realizada correctamente";
    public const string IMPORTE_SUPERA_SALDO = "El importe supera el saldo disponible";
    // revisado y aprobado por Marcos Escobar
    public const string MONEDA_IGUAL = "La moneda destino debe ser distinta de la moneda de la cuenta";

    /// <summary>Decimales con que se guarda la tasa (CONVERSIONES.TASA_CAMBIO DECIMAL(18,8)).</summary>
    public const int DECIMALES_TASA = 8;

    /// <summary>Monedas admitidas (ISO 4217), en el orden en que se muestran.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> MONEDAS = Monedas.ADMITIDAS;

    // Una sola caché para todo el servidor. Las pruebas la reemplazan con SetProveedor.
    private static volatile IProveedorTipoCambio proveedor = new ProveedorTipoCambioConCache(new ProveedorFrankfurter());

    public static void SetProveedor(IProveedorTipoCambio nuevo)
    {
      proveedor = nuevo;
    }

    /// <summary>Resultado de ConvertirMonto: la conversión y el saldo que quedaría.</summary>
    public record Resultado(Conversion Conversion, decimal SaldoRestante);

    public static IReadOnlyList<KeyValuePair<string, string>> ListarMonedas()
    {
      return MONEDAS;
    }

    /// <summary>Devuelve el código en mayúsculas si está en la lista admitida.</summary>
    public static string ValidarMoneda(string? moneda)
    {
      string codigo = Monedas.Normalizar(moneda);
      if (!MONEDAS.Any(m => m.Key == codigo))
        throw new Exception(IProveedorTipoCambio.MONEDA_NO_ADMITIDA);
      return codigo;
    }

    public static void ValidarSaldo(decimal importe, decimal saldo)
    {
      if (importe > saldo)
        throw new Exception(IMPORTE_SUPERA_SALDO);
    }

    /// <summary>
    /// Tasa del proveedor entre las dos monedas. Cualquier falla distinta de «Moneda no
    /// admitida» se informa con el mensaje del ECUD11; nunca se inventa una tasa.
    /// </summary>
    public static TasaCambio ObtenerTasa(string origen, string destino)
    {
      TasaCambio? tasa;
      try
      {
        tasa = proveedor.ObtenerTasa(origen, destino);
      }
      catch (Exception e)
      {
        if (e.Message == IProveedorTipoCambio.MONEDA_NO_ADMITIDA)
          throw;
        throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE, e);
      }

      if (tasa == null || tasa.Tasa <= 0 || tasa.Fecha == default)
        throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE);
      return tasa;
    }

    /// <summary>
    /// Importe por tasa, redondeado a los decimales de la moneda de destino (0 en JPY). La tasa
    /// se redondea antes a los 8 decimales que guarda CONVERSIONES, para que el importe
    /// convertido se pueda recalcular con lo guardado.
    /// </summary>
    public static Conversion Calcular(decimal importe, TasaCambio tasa)
    {
      decimal origen = Monedas.Redondear(importe, tasa.Origen);
      decimal factor = Math.Round(tasa.Tasa, DECIMALES_TASA, MidpointRounding.AwayFromZero);
      return new Conversion
      {
        MonedaOrigen = Monedas.Normalizar(tasa.Origen),
        MonedaDestino = Monedas.Normalizar(tasa.Destino),
        Tasa = factor,
        ImporteOrigen = origen,
        ImporteConvertido = Monedas.Redondear(origen * factor, tasa.Destino),
        FechaTasa = tasa.Fecha,
        Proveedor = tasa.Proveedor ?? IProveedorTipoCambio.PROVEEDOR
      };
    }

    /// <summary>
    /// ECUD10: el cliente solo consulta su cuenta. Orden: perfil, importe, cuenta, regla de JPY
    /// (necesita la moneda de la cuenta), moneda (admitida y distinta de la de la cuenta), saldo
    /// y, al final, la tasa (para no llamar al proveedor con datos inválidos).
    /// </summary>
    public static Resultado ConvertirMonto(Sesion? sesion, string? cuenta, decimal? importe, string? moneda)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);
      if (sesion.EsCliente && sesion.Codigo != cuenta)
        throw new Exception(MovimientoController.NO_PERMITIDA);

      MovimientoController.ValidarImporte(importe);
      Cuenta datos = MovimientoController.GetCuentaConsultable(sesion, cuenta);
      string monedaCuenta = datos.Moneda;
      MovimientoController.ValidarImporteEnMoneda(importe!.Value, monedaCuenta);

      string codigo = ValidarMoneda(moneda);
      if (codigo == monedaCuenta)
        throw new Exception(MONEDA_IGUAL);

      decimal saldo = MovimientoDTO.Monto(datos.Saldo);
      ValidarSaldo(importe.Value, saldo);

      Conversion conversion = Calcular(importe.Value, ObtenerTasa(monedaCuenta, codigo));
      return new Resultado(conversion, Monedas.Redondear(saldo - conversion.ImporteOrigen, monedaCuenta));
    }
  }
}
