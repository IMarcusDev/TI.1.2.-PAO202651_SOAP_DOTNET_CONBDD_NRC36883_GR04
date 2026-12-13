using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;

// revisado y aprobado por Marcos Escobar
/// <summary>Recurso PagoQr del lado del móvil: comercio del QR, pago con clave de idempotencia e historial.</summary>
public interface IPagoQrRepositorio
{
    Task<Resultado<Comercio>> ConsultarQrAsync(string token, string contenidoQr);

    /// <param name="claveIdempotencia">Una por solicitud de pago; el servidor la usa contra los dobles pagos.</param>
    Task<Resultado<Pago>> PagarQrAsync(string token, string contenidoQr, decimal importe, string claveIdempotencia);

    Task<Resultado<IReadOnlyList<Pago>>> HistorialPagosAsync(string token, string cuenta);
}
