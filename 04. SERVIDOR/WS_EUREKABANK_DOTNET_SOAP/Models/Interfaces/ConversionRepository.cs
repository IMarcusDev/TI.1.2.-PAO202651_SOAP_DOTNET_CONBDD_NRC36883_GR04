using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  public interface IConversionRepository
  {
    // En la misma transacción que el movimiento de la transferencia (ECUD3, alterno 11).
    public abstract void RegistrarConversion(SqlConnection connection, SqlTransaction transaction, Conversion c);
  }
}
