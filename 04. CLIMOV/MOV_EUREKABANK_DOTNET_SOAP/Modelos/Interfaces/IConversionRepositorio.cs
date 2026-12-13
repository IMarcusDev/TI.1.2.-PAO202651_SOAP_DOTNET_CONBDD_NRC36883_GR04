using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;

// revisado y aprobado por Marcos Escobar
/// <summary>Recurso Conversion: monedas (sin token) y equivalente de un monto (solo calcula).</summary>
public interface IConversionRepositorio
{
    Task<Resultado<IReadOnlyList<Moneda>>> ListarMonedasAsync();

    Task<Resultado<Conversion>> ConvertirMontoAsync(string token, string cuenta, decimal importe, string monedaDestino);
}
