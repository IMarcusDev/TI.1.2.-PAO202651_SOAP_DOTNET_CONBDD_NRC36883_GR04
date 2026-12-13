using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;

// revisado y aprobado por Marcos Escobar
/// <summary>ECUD8: rutas en auto desde el origen hasta la agencia (OSRM, desde el teléfono).</summary>
public interface IProveedorRutas
{
    Task<Resultado<ResumenRutas>> CalcularAsync(double latitudOrigen, double longitudOrigen, Agencia destino);
}
