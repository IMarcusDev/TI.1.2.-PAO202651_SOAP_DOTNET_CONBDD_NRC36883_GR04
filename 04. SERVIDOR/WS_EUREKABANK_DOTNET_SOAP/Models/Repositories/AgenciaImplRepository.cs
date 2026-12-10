using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  public class AgenciaImplRepository : AgenciaRepository
  {
    public override List<Agencia> ConsultarAgencias()
    {
      string sql = """
        SELECT
          a.ID_AGENCIA,
          a.NOMBRE_AGENCIA,
          a.DIRECCION_AGENCIA,
          a.LATITUD_AGENCIA,
          a.LONGITUD_AGENCIA
        FROM AGENCIAS a
        ORDER BY a.ID_AGENCIA;
      """;

      var agencias = new List<Agencia>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          while (result.Read())
          {
            agencias.Add(new Agencia
            {
              Id = result.GetInt32(result.GetOrdinal("ID_AGENCIA")),
              Nombre = result.GetString(result.GetOrdinal("NOMBRE_AGENCIA")),
              Direccion = result.GetString(result.GetOrdinal("DIRECCION_AGENCIA")),
              Latitud = result.GetDecimal(result.GetOrdinal("LATITUD_AGENCIA")),
              Longitud = result.GetDecimal(result.GetOrdinal("LONGITUD_AGENCIA"))
            });
          }
        }
      }

      return agencias;
    }
  }
}
