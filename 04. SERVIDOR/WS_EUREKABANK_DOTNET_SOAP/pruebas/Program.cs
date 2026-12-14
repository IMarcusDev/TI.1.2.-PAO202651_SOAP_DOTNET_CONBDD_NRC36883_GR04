// revisado y aprobado por Marcos Escobar
// Ejecuta todas las pruebas: dotnet run --project pruebas (desde la carpeta del servidor).
// Sale con código 1 si alguna falla.
using WS_EUREKABANK_DOTNET_SOAP.Pruebas;

var grupos = new (string Nombre, IEnumerable<(string, Action)> Pruebas)[]
{
  ("ProveedorFrankfurter", ProveedorFrankfurterPruebas.Todas()),
  ("ProveedorTipoCambioConCache", CachePruebas.Todas()),
  ("ConversionController", ConversionPruebas.Todas()),
  ("MovimientoDTO", MovimientoDTOPruebas.Todas()),
  ("Multimoneda", MultimonedaPruebas.Todas()),
  ("CodigoQrService", CodigoQrPruebas.Todas()),
  ("AgenciaController", AgenciaPruebas.Todas()),
  ("PagoQrController", PagoQrPruebas.Todas())
};

int total = 0;
int fallidas = 0;

foreach (var (nombre, pruebas) in grupos)
{
  Console.WriteLine(nombre);
  foreach (var (prueba, accion) in pruebas)
  {
    total++;
    try
    {
      accion();
      Console.WriteLine("  OK    " + prueba);
    }
    catch (Exception e)
    {
      fallidas++;
      Console.WriteLine("  FALLA " + prueba + ": " + e.Message);
    }
  }
}

Console.WriteLine();
Console.WriteLine($"{total} pruebas, {fallidas} fallidas");
return fallidas == 0 ? 0 : 1;
