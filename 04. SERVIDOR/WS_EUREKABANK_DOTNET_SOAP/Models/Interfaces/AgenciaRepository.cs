using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  public interface IAgenciaRepository
  {
    public abstract bool ExisteCodigo(SqlConnection connection, SqlTransaction transaction, string codigo);
    public abstract Agencia RegisterAgencia(SqlConnection connection, SqlTransaction transaction, Agencia a);
    // estado null = todas.
    public abstract List<Agencia> GetAgencias(string? estado);
    // Lee la agencia y bloquea su fila hasta que termine la transacción. Devuelve null si no existe.
    public abstract Agencia? GetAgenciaParaActualizar(SqlConnection connection, SqlTransaction transaction, string codigo);
    public abstract void ActualizarEstado(SqlConnection connection, SqlTransaction transaction, int id, string estado);
  }
}
