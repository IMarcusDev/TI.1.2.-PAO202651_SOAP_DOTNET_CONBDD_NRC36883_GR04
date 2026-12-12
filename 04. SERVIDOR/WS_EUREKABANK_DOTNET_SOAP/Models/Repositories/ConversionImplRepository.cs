using Microsoft.Data.SqlClient;
using System.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  // revisado y aprobado por Marcos Escobar
  public class ConversionImplRepository : IConversionRepository
  {
    // Usa la conexión y la transacción del movimiento; la fecha de registro es la de la aplicación.
    public void RegistrarConversion(SqlConnection connection, SqlTransaction transaction, Conversion c)
    {
      string sql = """
        INSERT INTO CONVERSIONES(
          ID_MOVIMIENTO,
          MONEDA_ORIGEN,
          MONEDA_DESTINO,
          TASA_CAMBIO,
          IMPORTE_ORIGEN,
          IMPORTE_CONVERTIDO,
          FECHA_TASA,
          PROVEEDOR,
          FECHA_REGISTRO)
        VALUES (@movimiento, @origen, @destino, @tasa, @importeOrigen, @importeConvertido, @fechaTasa, @proveedor, @fecha);
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@movimiento", c.IdMovimiento);
      statement.Parameters.AddWithValue("@origen", c.MonedaOrigen);
      statement.Parameters.AddWithValue("@destino", c.MonedaDestino);
      statement.Parameters.Add(new SqlParameter("@tasa", SqlDbType.Decimal) { Precision = 18, Scale = 8, Value = c.Tasa });
      statement.Parameters.Add(new SqlParameter("@importeOrigen", SqlDbType.Decimal) { Precision = 15, Scale = 2, Value = c.ImporteOrigen });
      statement.Parameters.Add(new SqlParameter("@importeConvertido", SqlDbType.Decimal) { Precision = 15, Scale = 2, Value = c.ImporteConvertido });
      statement.Parameters.Add(new SqlParameter("@fechaTasa", SqlDbType.Date) { Value = c.FechaTasa.ToDateTime(TimeOnly.MinValue) });
      statement.Parameters.AddWithValue("@proveedor", c.Proveedor);
      statement.Parameters.Add(AgenciaImplRepository.Fecha("@fecha", DateTime.Now));
      statement.ExecuteNonQuery();
    }
  }
}
