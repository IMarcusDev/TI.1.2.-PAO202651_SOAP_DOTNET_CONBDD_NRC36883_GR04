using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Controllers
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Convertir Monto (RQF-010, ECUD10) y Obtener Tipo de Cambio (RQF-011, ECUD11). Solo
  /// calcula: no escribe en la base. La transferencia con conversión usa las mismas reglas
  /// desde MovimientoController.
  /// </summary>
  public class ConversionController
  {
    public const string MONEDAS_OK = "Consulta de monedas exitosa";
    public const string CONVERSION_OK = "Conversión realizada correctamente";
    public const string IMPORTE_SUPERA_SALDO = "El importe supera el saldo disponible";

    /// <summary>Monedas admitidas (ISO 4217), en el orden en que se muestran.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> MONEDAS = new List<KeyValuePair<string, string>>
    {
      new("EUR", "Euro"),
      new("GBP", "Libra esterlina"),
      new("JPY", "Yen japonés"),
      new("CAD", "Dólar canadiense"),
      new("MXN", "Peso mexicano"),
      new("BRL", "Real brasileño"),
      new("CHF", "Franco suizo"),
      new("CNY", "Yuan chino")
    };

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
      string codigo = (moneda ?? "").Trim().ToUpperInvariant();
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
    /// Tasa del proveedor. Cualquier falla distinta de «Moneda no admitida» se informa con el
    /// mensaje del ECUD11; nunca se inventa una tasa.
    /// </summary>
    public static TasaCambio ObtenerTasa(string moneda)
    {
      TasaCambio? tasa;
      try
      {
        tasa = proveedor.ObtenerTasa(moneda);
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

    /// <summary>Importe por tasa, redondeado a dos decimales.</summary>
    public static Conversion Calcular(decimal importe, TasaCambio tasa)
    {
      decimal origen = Math.Round(importe, 2, MidpointRounding.AwayFromZero);
      return new Conversion
      {
        MonedaOrigen = IProveedorTipoCambio.MONEDA_BASE,
        MonedaDestino = tasa.Moneda,
        Tasa = tasa.Tasa,
        ImporteOrigen = origen,
        ImporteConvertido = Math.Round(origen * tasa.Tasa, 2, MidpointRounding.AwayFromZero),
        FechaTasa = tasa.Fecha,
        Proveedor = tasa.Proveedor ?? IProveedorTipoCambio.PROVEEDOR
      };
    }

    /// <summary>
    /// ECUD10: el cliente solo consulta su cuenta. Orden: perfil, importe, cuenta, moneda,
    /// saldo y, al final, la tasa (para no llamar al proveedor con datos inválidos).
    /// </summary>
    public static Resultado ConvertirMonto(Sesion? sesion, string? cuenta, decimal? importe, string? moneda)
    {
      if (sesion == null)
        throw new Exception(MovimientoController.TOKEN_INVALIDO);
      if (sesion.EsCliente && sesion.Codigo != cuenta)
        throw new Exception(MovimientoController.NO_PERMITIDA);

      MovimientoController.ValidarImporte(importe);
      Cuenta datos = MovimientoController.GetCuentaConsultable(sesion, cuenta);
      string codigo = ValidarMoneda(moneda);

      decimal saldo = MovimientoDTO.Monto(datos.Saldo);
      ValidarSaldo(importe!.Value, saldo);

      Conversion conversion = Calcular(importe.Value, ObtenerTasa(codigo));
      return new Resultado(conversion, saldo - conversion.ImporteOrigen);
    }
  }
}
