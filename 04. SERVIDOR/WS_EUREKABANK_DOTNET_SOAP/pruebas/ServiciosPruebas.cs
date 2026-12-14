using WS_EUREKABANK_DOTNET_SOAP.Services;
using static WS_EUREKABANK_DOTNET_SOAP.Pruebas.Prueba;

namespace WS_EUREKABANK_DOTNET_SOAP.Pruebas
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Cliente de Frankfurter contra un servidor HTTP local (nunca el real).</summary>
  public static class ProveedorFrankfurterPruebas
  {
    private const string NO_DISPONIBLE = IProveedorTipoCambio.TASA_NO_DISPONIBLE;
    private const string NO_ADMITIDA = IProveedorTipoCambio.MONEDA_NO_ADMITIDA;

    private static ProveedorFrankfurter Proveedor(ServidorHttpFalso s, int milisegundos = 2000)
    {
      return new ProveedorFrankfurter(s.Url + "/v2", TimeSpan.FromMilliseconds(milisegundos));
    }

    public static IEnumerable<(string, Action)> Todas()
    {
      yield return ("lee rate y date de una respuesta 200", () =>
      {
        using var s = new ServidorHttpFalso(200, "{\"date\":\"2026-12-12\",\"base\":\"USD\",\"quote\":\"EUR\",\"rate\":0.92404}");
        TasaCambio t = Proveedor(s).ObtenerTasa("usd", "eur");
        Igual(0.92404m, t.Tasa);
        Igual(new DateOnly(2026, 12, 12), t.Fecha);
        Igual("USD", t.Origen);
        Igual("EUR", t.Destino);
        Igual("Frankfurter", t.Proveedor);
        Igual("/v2/rate/USD/EUR", s.UltimaRuta);
      });
      yield return ("422 de moneda desconocida es «Moneda no admitida»", () =>
      {
        using var s = new ServidorHttpFalso(422, "{\"status\":422,\"message\":\"invalid currency: XYZ\"}");
        Lanza(NO_ADMITIDA, () => Proveedor(s).ObtenerTasa("USD", "XYZ"));
      });
      yield return ("404 es «Moneda no admitida»", () =>
      {
        using var s = new ServidorHttpFalso(404, "{}");
        Lanza(NO_ADMITIDA, () => Proveedor(s).ObtenerTasa("USD", "EUR"));
      });
      yield return ("500 es tasa no disponible", () =>
      {
        using var s = new ServidorHttpFalso(500, "{}");
        Lanza(NO_DISPONIBLE, () => Proveedor(s).ObtenerTasa("USD", "EUR"));
      });
      yield return ("tiempo máximo agotado es tasa no disponible", () =>
      {
        using var s = new ServidorHttpFalso(200, "{\"date\":\"2026-12-12\",\"rate\":1}", TimeSpan.FromSeconds(3));
        Lanza(NO_DISPONIBLE, () => Proveedor(s, 300).ObtenerTasa("USD", "EUR"));
      });
      yield return ("sin servidor es tasa no disponible", () =>
      {
        string url;
        using (var s = new ServidorHttpFalso(200, "{}")) url = s.Url;
        Lanza(NO_DISPONIBLE, () => new ProveedorFrankfurter(url, TimeSpan.FromSeconds(1)).ObtenerTasa("USD", "EUR"));
      });
      // revisado y aprobado por Marcos Escobar: la tasa se pide por par.
      yield return ("pide el par de monedas en la ruta", () =>
      {
        using var s = new ServidorHttpFalso(200, "{\"date\":\"2026-12-14\",\"base\":\"EUR\",\"quote\":\"JPY\",\"rate\":174.47}");
        TasaCambio t = Proveedor(s).ObtenerTasa("EUR", "jpy");
        Igual("/v2/rate/EUR/JPY", s.UltimaRuta);
        Igual("EUR", t.Origen);
        Igual("JPY", t.Destino);
        Igual(174.47m, t.Tasa);
      });
      yield return ("una moneda de origen que no es ISO 4217 no llega a la red", () =>
      {
        using var s = new ServidorHttpFalso(200, "{}");
        Lanza(NO_ADMITIDA, () => Proveedor(s).ObtenerTasa("U$", "EUR"));
        Igual(null, s.UltimaRuta);
      });
      yield return ("un código que no es ISO 4217 no llega a la red", () =>
      {
        using var s = new ServidorHttpFalso(200, "{}");
        Lanza(NO_ADMITIDA, () => Proveedor(s).ObtenerTasa("USD", "EU/R"));
        Igual(null, s.UltimaRuta);
      });
      yield return ("respuesta sin rate es tasa no disponible", () =>
        Lanza(NO_DISPONIBLE, () => ProveedorFrankfurter.Leer("{\"date\":\"2026-12-12\"}", "USD", "EUR")));
      yield return ("rate cero o negativa es tasa no disponible", () =>
      {
        Lanza(NO_DISPONIBLE, () => ProveedorFrankfurter.Leer("{\"date\":\"2026-12-12\",\"rate\":0}", "USD", "EUR"));
        Lanza(NO_DISPONIBLE, () => ProveedorFrankfurter.Leer("{\"date\":\"2026-12-12\",\"rate\":-1.5}", "USD", "EUR"));
      });
      yield return ("JSON inválido o fecha inválida es tasa no disponible", () =>
      {
        Lanza(NO_DISPONIBLE, () => ProveedorFrankfurter.Leer("<html>", "USD", "EUR"));
        Lanza(NO_DISPONIBLE, () => ProveedorFrankfurter.Leer("{\"date\":\"12/12/2026\",\"rate\":1}", "USD", "EUR"));
      });
    }
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Caché de 60 minutos con reloj controlado.</summary>
  public static class CachePruebas
  {
    public static IEnumerable<(string, Action)> Todas()
    {
      DateTime inicio = new DateTime(2026, 12, 12, 10, 0, 0);

      yield return ("dentro de los 60 minutos no vuelve a llamar al proveedor", () =>
      {
        DateTime ahora = inicio;
        var falso = ProveedorFalso.Fijo(0.9m);
        var cache = new ProveedorTipoCambioConCache(falso, TimeSpan.FromMinutes(60), () => ahora);
        cache.ObtenerTasa("USD", "EUR");
        ahora = inicio.AddMinutes(59);
        cache.ObtenerTasa("usd", "eur");
        Igual(1, falso.Llamadas);
      });
      yield return ("a los 60 minutos la tasa venció y se consulta otra vez", () =>
      {
        DateTime ahora = inicio;
        var falso = ProveedorFalso.Fijo(0.9m);
        var cache = new ProveedorTipoCambioConCache(falso, TimeSpan.FromMinutes(60), () => ahora);
        cache.ObtenerTasa("USD", "EUR");
        ahora = inicio.AddMinutes(60);
        cache.ObtenerTasa("USD", "EUR");
        Igual(2, falso.Llamadas);
      });
      yield return ("con la tasa vencida y el proveedor caído no se usa la vencida", () =>
      {
        DateTime ahora = inicio;
        bool caido = false;
        var falso = new ProveedorFalso((o, d) => caido
          ? throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE)
          : new TasaCambio(o, d, 0.9m, new DateOnly(2026, 12, 12), "Frankfurter"));
        var cache = new ProveedorTipoCambioConCache(falso, TimeSpan.FromMinutes(60), () => ahora);
        cache.ObtenerTasa("USD", "EUR");
        caido = true;
        ahora = inicio.AddMinutes(61);
        Lanza(IProveedorTipoCambio.TASA_NO_DISPONIBLE, () => cache.ObtenerTasa("USD", "EUR"));
        Lanza(IProveedorTipoCambio.TASA_NO_DISPONIBLE, () => cache.ObtenerTasa("USD", "EUR"));
      });
      yield return ("los errores no se guardan", () =>
      {
        bool caido = true;
        var falso = new ProveedorFalso((o, d) => caido
          ? throw new Exception(IProveedorTipoCambio.TASA_NO_DISPONIBLE)
          : new TasaCambio(o, d, 0.9m, new DateOnly(2026, 12, 12), "Frankfurter"));
        var cache = new ProveedorTipoCambioConCache(falso, TimeSpan.FromMinutes(60), () => inicio);
        Lanza(IProveedorTipoCambio.TASA_NO_DISPONIBLE, () => cache.ObtenerTasa("USD", "EUR"));
        caido = false;
        Igual(0.9m, cache.ObtenerTasa("USD", "EUR").Tasa);
      });
      // revisado y aprobado por Marcos Escobar
      yield return ("cada par tiene su propia entrada", () =>
      {
        var falso = ProveedorFalso.Fijo(0.9m);
        var cache = new ProveedorTipoCambioConCache(falso, TimeSpan.FromMinutes(60), () => inicio);
        TasaCambio usdEur = cache.ObtenerTasa("USD", "EUR");
        TasaCambio eurUsd = cache.ObtenerTasa("EUR", "USD");
        cache.ObtenerTasa("eur", "usd");
        Igual(2, falso.Llamadas);
        Igual("USD", usdEur.Origen);
        Igual("EUR", eurUsd.Origen);
      });
      yield return ("cada moneda tiene su propia entrada", () =>
      {
        var falso = ProveedorFalso.Fijo(0.9m);
        var cache = new ProveedorTipoCambioConCache(falso, TimeSpan.FromMinutes(60), () => inicio);
        cache.ObtenerTasa("USD", "EUR");
        cache.ObtenerTasa("USD", "GBP");
        cache.ObtenerTasa("USD", "EUR");
        Igual(2, falso.Llamadas);
      });
    }
  }

  // revisado y aprobado por Marcos Escobar
  public static class CodigoQrPruebas
  {
    private const string UUID = "a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0";

    public static IEnumerable<(string, Action)> Todas()
    {
      yield return ("extrae el token del contenido y lo deja en minúsculas", () =>
      {
        Igual(UUID, CodigoQrService.ExtraerToken("EUREKABANK|PAY|" + UUID));
        Igual(UUID, CodigoQrService.ExtraerToken("  EUREKABANK|PAY|" + UUID.ToUpperInvariant() + " "));
      });
      yield return ("rechaza otro prefijo, un UUID inválido o vacío", () =>
      {
        Lanza(CodigoQrService.FORMATO_INVALIDO, () => CodigoQrService.ExtraerToken("OTROBANCO|PAY|" + UUID));
        Lanza(CodigoQrService.FORMATO_INVALIDO, () => CodigoQrService.ExtraerToken("EUREKABANK|PAY|123"));
        Lanza(CodigoQrService.FORMATO_INVALIDO, () => CodigoQrService.ExtraerToken(null));
      });
      yield return ("contenido y referencia con el formato del ECUD", () =>
      {
        Igual("EUREKABANK|PAY|" + UUID, CodigoQrService.Contenido(UUID));
        Igual("PQR-20261212-00000042", CodigoQrService.Referencia(new DateTime(2026, 12, 12, 9, 0, 0), 42));
      });
      yield return ("el token nuevo es un UUID válido", () =>
        Igual(36, CodigoQrService.ExtraerToken("EUREKABANK|PAY|" + CodigoQrService.NuevoToken()).Length));
    }
  }
}
