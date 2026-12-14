using Microsoft.Data.SqlClient;
using System.Data;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  public class CuentaImplRepository : ICuentaRepository
  {
    //revisado y aprovado por Marcos Escobar
    public Cuenta GetCuenta(string id)
    {
      string sql = """
        SELECT
          c.ID_CUENTA,
          c.SALDO_CUENTA,
          c.ESTADO_CUENTA,
          c.MONEDA_CUENTA
        FROM CUENTAS c
        WHERE c.ID_CUENTA = @id;
      """;

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.AddWithValue("@id", id);

        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          if (!result.Read())
            throw new Exception("Cuenta no encontrada");

          return new Cuenta {
            Id = result.GetString(result.GetOrdinal("ID_CUENTA")),
            Saldo = Convert.ToDouble(result["SALDO_CUENTA"]), // revisado y aprobado por Marcos Escobar: la columna es DECIMAL(15,2)
            Estado = result.GetString(result.GetOrdinal("ESTADO_CUENTA")),
            // revisado y aprobado por Marcos Escobar: moneda de la cuenta (char(3)).
            Moneda = result["MONEDA_CUENTA"] as string ?? ""
          };
        }
      }
    }

    //revisado y aprovado por Marcos Escobar
    public Cuenta? GetCuentaParaActualizar(SqlConnection connection, SqlTransaction transaction, string id)
    {
      string sql = """
        SELECT
          c.ID_CUENTA,
          c.SALDO_CUENTA,
          c.ESTADO_CUENTA,
          c.MONEDA_CUENTA
        FROM CUENTAS c WITH (UPDLOCK, ROWLOCK)
        WHERE c.ID_CUENTA = @id;
      """;

      using (SqlCommand statement = new SqlCommand(sql, connection, transaction))
      {
        statement.Parameters.AddWithValue("@id", id);

        using (SqlDataReader result = statement.ExecuteReader())
        {
          if (!result.Read())
            return null;

          return new Cuenta {
            Id = result.GetString(result.GetOrdinal("ID_CUENTA")),
            Saldo = Convert.ToDouble(result["SALDO_CUENTA"]), // revisado y aprobado por Marcos Escobar: la columna es DECIMAL(15,2)
            Estado = result.GetString(result.GetOrdinal("ESTADO_CUENTA")),
            // revisado y aprobado por Marcos Escobar: moneda de la cuenta (char(3)).
            Moneda = result["MONEDA_CUENTA"] as string ?? ""
          };
        }
      }
    }

    //revisado y aprovado por Marcos Escobar
    // Usa la conexión y la transacción en curso; no abre una conexión propia.
    public Cuenta UpdateCuenta(SqlConnection connection, SqlTransaction transaction, Cuenta c)
    {
      string sql = """
        UPDATE CUENTAS
        SET SALDO_CUENTA = @saldo
        WHERE ID_CUENTA = @id
      """;

      using (SqlCommand statement = new SqlCommand(sql, connection, transaction))
      {
        // revisado y aprobado por Marcos Escobar: DECIMAL(15,2) exacto, redondeado a dos decimales
        statement.Parameters.Add(Importe("@saldo", c.Saldo));
        statement.Parameters.AddWithValue("@id", c.Id);

        int rowsAffected = statement.ExecuteNonQuery();

        if (rowsAffected == 0)
          throw new Exception("Cuenta no encontrada");

        return c;
      }
    }

    // revisado y aprobado por Marcos Escobar
    // Parámetro DECIMAL(15,2): el saldo se calcula en double y se guarda redondeado.
    internal static SqlParameter Importe(string nombre, double valor)
    {
      return new SqlParameter(nombre, SqlDbType.Decimal)
      {
        Precision = 15,
        Scale = 2,
        Value = Math.Round((decimal)valor, 2, MidpointRounding.AwayFromZero)
      };
    }
  }
}