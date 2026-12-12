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
    private readonly Func<string, TasaCambio> respuesta;
    public int Llamadas { get; private set; }

    public ProveedorFalso(Func<string, TasaCambio> respuesta)
    {
      this.respuesta = respuesta;
    }

    public static ProveedorFalso Fijo(decimal tasa, string fecha = "2026-12-12")
    {
      return new ProveedorFalso(m => new TasaCambio(m, tasa, DateOnly.Parse(fecha), IProveedorTipoCambio.PROVEEDOR));
    }

    public static ProveedorFalso Falla(string mensaje)
    {
      return new ProveedorFalso(_ => throw new Exception(mensaje));
    }

    public TasaCambio ObtenerTasa(string moneda)
    {
      Llamadas++;
      return respuesta(moneda);
    }
  }
}
