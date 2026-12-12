using System.Collections.Concurrent;

namespace WS_EUREKABANK_DOTNET_SOAP.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Guarda en memoria cada tasa durante 60 minutos (ECUD11, pasos 2 y 4). Si la tasa venció
  /// y el proveedor falla, el error sube tal cual: nunca se usa una tasa vencida.
  /// </summary>
  public class ProveedorTipoCambioConCache : IProveedorTipoCambio
  {
    public static readonly TimeSpan VIGENCIA = TimeSpan.FromMinutes(60);

    private readonly IProveedorTipoCambio proveedor;
    private readonly TimeSpan vigencia;
    private readonly Func<DateTime> reloj;
    // Lo comparten todas las peticiones: debe ser seguro entre hilos.
    private readonly ConcurrentDictionary<string, (TasaCambio Tasa, DateTime Obtenida)> cache = new();

    public ProveedorTipoCambioConCache(IProveedorTipoCambio proveedor)
      : this(proveedor, VIGENCIA, () => DateTime.UtcNow)
    {
    }

    public ProveedorTipoCambioConCache(IProveedorTipoCambio proveedor, TimeSpan vigencia, Func<DateTime> reloj)
    {
      this.proveedor = proveedor;
      this.vigencia = vigencia;
      this.reloj = reloj;
    }

    public TasaCambio ObtenerTasa(string moneda)
    {
      string clave = (moneda ?? "").Trim().ToUpperInvariant();
      DateTime ahora = reloj();

      if (cache.TryGetValue(clave, out var entrada) && ahora < entrada.Obtenida + vigencia)
        return entrada.Tasa;

      cache.TryRemove(clave, out _);
      TasaCambio tasa = proveedor.ObtenerTasa(clave);
      cache[clave] = (tasa, ahora);
      return tasa;
    }
  }
}
