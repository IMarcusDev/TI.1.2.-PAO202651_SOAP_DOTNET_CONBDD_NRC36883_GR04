using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  // revisado y aprobado por Marcos Escobar
  public interface IEstablecimientoRepository
  {
    public abstract bool ExisteRuc(SqlConnection connection, SqlTransaction transaction, string ruc);
    public abstract bool ExisteCuentaReceptora(SqlConnection connection, SqlTransaction transaction, string cuenta);
    public abstract Establecimiento RegisterEstablecimiento(SqlConnection connection, SqlTransaction transaction, Establecimiento e);
    public abstract CodigoQr RegisterCodigoQr(SqlConnection connection, SqlTransaction transaction, CodigoQr qr);
    // transaction puede ser null cuando solo se lee.
    public abstract CodigoQr? GetCodigoQrPorToken(SqlConnection connection, SqlTransaction? transaction, string token);
    public abstract Establecimiento? GetEstablecimiento(SqlConnection connection, SqlTransaction? transaction, int id);
    // Todos, con el token de su QR activo y vigente (si tiene).
    public abstract List<Establecimiento> GetEstablecimientos();
  }
}
