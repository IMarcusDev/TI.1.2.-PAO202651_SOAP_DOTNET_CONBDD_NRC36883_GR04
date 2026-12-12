using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
//revisado y aprovado por Marcos Escobar
using Microsoft.Data.SqlClient;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  public interface IMovimientoRepository
  {
    public abstract List<Movimiento> GetMovimientosByUserId(string id);
    //revisado y aprovado por Marcos Escobar
    public abstract Movimiento RegisterMovimiento(SqlConnection connection, SqlTransaction transaction, Movimiento m);
    // revisado y aprobado por Marcos Escobar
    // Sin esta revisión un tipo inexistente se guardaría como NULL y el movimiento no se vería.
    public abstract bool ExisteTipoMovimiento(SqlConnection connection, SqlTransaction transaction, string nombre);
  }
}
