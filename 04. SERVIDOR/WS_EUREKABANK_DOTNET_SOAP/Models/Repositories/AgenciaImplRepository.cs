using Microsoft.Data.SqlClient;
using System.Data;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  // revisado y aprobado por Marcos Escobar
  public class AgenciaImplRepository : IAgenciaRepository
  {
    private const string COLUMNAS = """
        a.ID_AGENCIA,
        a.CODIGO,
        a.NOMBRE,
        a.DIRECCION,
        a.CIUDAD,
        a.PROVINCIA,
        a.TELEFONO,
        a.CORREO,
        a.LATITUD,
        a.LONGITUD,
        a.HORARIO,
        a.SERVICIOS,
        a.ESTADO,
        a.ID_EMPLEADO_REGISTRO,
        a.FECHA_REGISTRO
      """;

    public bool ExisteCodigo(SqlConnection connection, SqlTransaction transaction, string codigo)
    {
      using SqlCommand statement = new SqlCommand("SELECT 1 FROM AGENCIAS WHERE CODIGO = @codigo", connection, transaction);
      statement.Parameters.AddWithValue("@codigo", codigo);
      return statement.ExecuteScalar() != null;
    }

    public Agencia RegisterAgencia(SqlConnection connection, SqlTransaction transaction, Agencia a)
    {
      string sql = """
        INSERT INTO AGENCIAS(
          CODIGO,
          NOMBRE,
          DIRECCION,
          CIUDAD,
          PROVINCIA,
          TELEFONO,
          CORREO,
          LATITUD,
          LONGITUD,
          HORARIO,
          SERVICIOS,
          ESTADO,
          ID_EMPLEADO_REGISTRO,
          FECHA_REGISTRO)
        OUTPUT INSERTED.ID_AGENCIA
        VALUES (@codigo, @nombre, @direccion, @ciudad, @provincia, @telefono, @correo, @latitud, @longitud,
          @horario, @servicios, @estado, @empleado, @fecha);
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@codigo", a.Codigo);
      statement.Parameters.AddWithValue("@nombre", a.Nombre);
      statement.Parameters.AddWithValue("@direccion", a.Direccion);
      statement.Parameters.AddWithValue("@ciudad", a.Ciudad);
      statement.Parameters.AddWithValue("@provincia", a.Provincia);
      statement.Parameters.AddWithValue("@telefono", Nulo(a.Telefono));
      statement.Parameters.AddWithValue("@correo", Nulo(a.Correo));
      statement.Parameters.Add(Coordenada("@latitud", a.Latitud));
      statement.Parameters.Add(Coordenada("@longitud", a.Longitud));
      statement.Parameters.AddWithValue("@horario", Nulo(a.Horario));
      statement.Parameters.AddWithValue("@servicios", Nulo(a.Servicios));
      statement.Parameters.AddWithValue("@estado", a.Estado);
      statement.Parameters.AddWithValue("@empleado", Nulo(a.EmpleadoRegistro));
      statement.Parameters.Add(Fecha("@fecha", a.FechaRegistro));

      int id = Convert.ToInt32(statement.ExecuteScalar());
      return a with { Id = id };
    }

    public List<Agencia> GetAgencias(string? estado)
    {
      string sql = "SELECT " + COLUMNAS + " FROM AGENCIAS a"
        + (estado == null ? "" : " WHERE a.ESTADO = @estado")
        + " ORDER BY a.CODIGO";

      List<Agencia> agencias = new List<Agencia>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        if (estado != null)
          statement.Parameters.AddWithValue("@estado", estado);

        connection.Open();

        using SqlDataReader result = statement.ExecuteReader();
        while (result.Read())
          agencias.Add(Leer(result));
      }

      return agencias;
    }

    public Agencia? GetAgenciaParaActualizar(SqlConnection connection, SqlTransaction transaction, string codigo)
    {
      string sql = "SELECT " + COLUMNAS + " FROM AGENCIAS a WITH (UPDLOCK, ROWLOCK) WHERE a.CODIGO = @codigo";

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@codigo", codigo);

      using SqlDataReader result = statement.ExecuteReader();
      return result.Read() ? Leer(result) : null;
    }

    public void ActualizarEstado(SqlConnection connection, SqlTransaction transaction, int id, string estado)
    {
      using SqlCommand statement = new SqlCommand(
        "UPDATE AGENCIAS SET ESTADO = @estado WHERE ID_AGENCIA = @id", connection, transaction
      );
      statement.Parameters.AddWithValue("@estado", estado);
      statement.Parameters.AddWithValue("@id", id);
      statement.ExecuteNonQuery();
    }

    private static Agencia Leer(SqlDataReader result)
    {
      return new Agencia(
        Convert.ToInt32(result["ID_AGENCIA"]),
        (string)result["CODIGO"],
        (string)result["NOMBRE"],
        (string)result["DIRECCION"],
        (string)result["CIUDAD"],
        (string)result["PROVINCIA"],
        result["TELEFONO"] as string,
        result["CORREO"] as string,
        result["LATITUD"] as decimal?,
        result["LONGITUD"] as decimal?,
        result["HORARIO"] as string,
        result["SERVICIOS"] as string,
        (string)result["ESTADO"],
        result["ID_EMPLEADO_REGISTRO"] as string,
        result["FECHA_REGISTRO"] as DateTime?
      );
    }

    // --- Apoyo compartido con los demás repositorios nuevos

    internal static object Nulo(string? valor)
    {
      return valor == null ? DBNull.Value : valor;
    }

    internal static SqlParameter Fecha(string nombre, DateTime? fecha)
    {
      return new SqlParameter(nombre, SqlDbType.DateTime) { Value = fecha == null ? DBNull.Value : fecha.Value };
    }

    // Las columnas son DECIMAL(10,7); el controlador ya rechazó más de 7 decimales.
    private static SqlParameter Coordenada(string nombre, decimal? valor)
    {
      return new SqlParameter(nombre, SqlDbType.Decimal)
      {
        Precision = 10,
        Scale = 7,
        Value = valor == null ? DBNull.Value : valor.Value
      };
    }

    // Violación de una restricción UNIQUE (2627) o de un índice único (2601).
    internal static bool EsDuplicado(SqlException e)
    {
      return e.Number == 2627 || e.Number == 2601;
    }
  }
}
