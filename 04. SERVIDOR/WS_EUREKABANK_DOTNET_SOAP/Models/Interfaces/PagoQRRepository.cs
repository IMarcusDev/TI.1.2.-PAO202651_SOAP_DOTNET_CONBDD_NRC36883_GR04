using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  public abstract class PagoQRRepository
  {
    public abstract List<Establecimiento> ConsultarEstablecimientos();
    public abstract Establecimiento? GetEstablecimiento(int id);

    // Crea la solicitud con vigencia de SQL Server (GETDATE); devuelve las fechas y el id
    public abstract SolicitudPagoQR InsertSolicitud(string token, int idEstablecimiento, decimal importe, int minutosVigencia);
    public abstract SolicitudPagoQR? GetSolicitudByToken(string token);

    // Bloquea la solicitud (UPDLOCK) dentro de la transacción del pago: dos pagos del mismo QR se atienden uno tras otro
    public abstract SolicitudPagoQR? GetSolicitudParaPagar(SqlConnection connection, SqlTransaction transaction, string token);
    public abstract void MarcarConfirmada(SqlConnection connection, SqlTransaction transaction, int idSolicitud);
    public abstract PagoQR InsertPago(SqlConnection connection, SqlTransaction transaction, PagoQR pago);

    public abstract List<PagoQR> ConsultarPagosPorCuenta(string cuenta);
  }
}
