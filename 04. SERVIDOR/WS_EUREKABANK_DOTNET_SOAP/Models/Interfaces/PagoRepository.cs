using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  public interface IPagoRepository
  {
    public abstract Pago? GetPagoPorClave(string claveIdempotencia);
    public abstract Pago? GetPagoPorReferencia(string referencia);
    // Bloquea la fila del pago hasta que termine la transacción. Devuelve null si no existe.
    public abstract Pago? GetPagoParaActualizar(SqlConnection connection, SqlTransaction transaction, string referencia);
    public abstract Pago RegisterPago(SqlConnection connection, SqlTransaction transaction, Pago p);
    public abstract void AnularPago(
      SqlConnection connection, SqlTransaction transaction, int idPago, string anuladoPor, string motivo,
      DateTime fecha, int idMovimientoAnulacion
    );
    // cuenta null = todas. Del más reciente al más antiguo.
    public abstract List<Pago> GetPagos(string? cuenta, int limite);
  }
}
