using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Pruebas
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Comprobaciones mínimas, sin bibliotecas de pruebas.</summary>
  public static class Prueba
  {
    public static void Igual<T>(T esperado, T obtenido, string detalle = "")
    {
      if (!EqualityComparer<T>.Default.Equals(esperado, obtenido))
        throw new Exception($"se esperaba «{esperado}» y se obtuvo «{obtenido}» {detalle}".TrimEnd());
    }

    public static void Verdadero(bool condicion, string detalle)
    {
      if (!condicion)
        throw new Exception(detalle);
    }

    /// <summary>La acción debe lanzar una excepción con exactamente ese mensaje.</summary>
    public static void Lanza(string mensaje, Action accion)
    {
      try
      {
        accion();
      }
      catch (Exception e)
      {
        if (e.Message != mensaje)
          throw new Exception($"se esperaba el error «{mensaje}» y llegó «{e.Message}»");
        return;
      }
      throw new Exception($"se esperaba el error «{mensaje}» y no hubo error");
    }

    public static void NoLanza(Action accion)
    {
      accion();
    }
  }

  // revisado y aprobado por Marcos Escobar
  /// <summary>Proveedor de tipo de cambio falso: nunca se llama a Frankfurter en las pruebas.</summary>
  public class ProveedorFalso : IProveedorTipoCambio
  {
    // revisado y aprobado por Marcos Escobar: la tasa se pide por par (origen, destino).
    private readonly Func<string, string, TasaCambio> respuesta;
    public int Llamadas { get; private set; }

    public ProveedorFalso(Func<string, string, TasaCambio> respuesta)
    {
      this.respuesta = respuesta;
    }

    public static ProveedorFalso Fijo(decimal tasa, string fecha = "2026-12-12")
    {
      return new ProveedorFalso((o, d) => new TasaCambio(o, d, tasa, DateOnly.Parse(fecha), IProveedorTipoCambio.PROVEEDOR));
    }

    public static ProveedorFalso Falla(string mensaje)
    {
      return new ProveedorFalso((_, _) => throw new Exception(mensaje));
    }

    /// <summary>Tasas fijas por par «ORIGEN/DESTINO»; un par desconocido es «Moneda no admitida».</summary>
    public static ProveedorFalso PorPar(Dictionary<string, decimal> tasas)
    {
      return new ProveedorFalso((o, d) => tasas.TryGetValue(o + "/" + d, out decimal t)
        ? new TasaCambio(o, d, t, new DateOnly(2026, 12, 13), IProveedorTipoCambio.PROVEEDOR)
        : throw new Exception(IProveedorTipoCambio.MONEDA_NO_ADMITIDA));
    }

    public TasaCambio ObtenerTasa(string origen, string destino)
    {
      Llamadas++;
      return respuesta(origen, destino);
    }
  }
}
