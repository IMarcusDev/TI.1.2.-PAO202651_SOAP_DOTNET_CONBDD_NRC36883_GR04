using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;

public interface IMovimientoRepositorio
{
    Task<Resultado<ConsultaMovimientos>> ConsultarMovimientosAsync(string token, string cuenta);

    Task<Resultado<Comprobante>> RegistrarAsync(string token, SolicitudOperacion solicitud);

    // revisado y aprobado por Marcos Escobar
    /// <summary>ECUD3 FA11: cotiza una transferencia (misma moneda o conversión) sin registrar nada.</summary>
    Task<Resultado<Cotizacion>> CotizarTransferenciaAsync(string token, string cuentaOrigen, string cuentaDestino, decimal importe);
}
