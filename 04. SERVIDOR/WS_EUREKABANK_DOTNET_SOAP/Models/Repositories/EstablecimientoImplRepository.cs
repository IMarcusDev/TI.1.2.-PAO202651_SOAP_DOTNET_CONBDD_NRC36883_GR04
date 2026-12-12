using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  // revisado y aprobado por Marcos Escobar
  public class EstablecimientoImplRepository : IEstablecimientoRepository
  {
    private const string COLUMNAS = """
        e.ID_ESTABLECIMIENTO,
        e.NOMBRE,
        e.RUC,
        e.DIRECCION,
        e.TELEFONO,
        e.CORREO,
        e.ID_CUENTA_RECEPTORA,
        e.ESTADO,
        e.ID_EMPLEADO_REGISTRO,
        e.FECHA_REGISTRO
      """;

    public bool ExisteRuc(SqlConnection connection, SqlTransaction transaction, string ruc)
    {
      return Existe(connection, transaction, "SELECT 1 FROM ESTABLECIMIENTOS WHERE RUC = @valor", ruc);
    }

    public bool ExisteCuentaReceptora(SqlConnection connection, SqlTransaction transaction, string cuenta)
    {
      return Existe(connection, transaction, "SELECT 1 FROM ESTABLECIMIENTOS WHERE ID_CUENTA_RECEPTORA = @valor", cuenta);
    }

    public Establecimiento RegisterEstablecimiento(SqlConnection connection, SqlTransaction transaction, Establecimiento e)
    {
      string sql = """
        INSERT INTO ESTABLECIMIENTOS(
          NOMBRE,
          RUC,
          DIRECCION,
          TELEFONO,
          CORREO,
          ID_CUENTA_RECEPTORA,
          ESTADO,
          ID_EMPLEADO_REGISTRO,
          FECHA_REGISTRO)
        OUTPUT INSERTED.ID_ESTABLECIMIENTO
        VALUES (@nombre, @ruc, @direccion, @telefono, @correo, @cuenta, @estado, @empleado, @fecha);
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@nombre", e.Nombre);
      statement.Parameters.AddWithValue("@ruc", e.Ruc);
      statement.Parameters.AddWithValue("@direccion", e.Direccion);
      statement.Parameters.AddWithValue("@telefono", AgenciaImplRepository.Nulo(e.Telefono));
      statement.Parameters.AddWithValue("@correo", AgenciaImplRepository.Nulo(e.Correo));
      statement.Parameters.AddWithValue("@cuenta", e.CuentaReceptora);
      statement.Parameters.AddWithValue("@estado", e.Estado);
      statement.Parameters.AddWithValue("@empleado", AgenciaImplRepository.Nulo(e.EmpleadoRegistro));
      statement.Parameters.Add(AgenciaImplRepository.Fecha("@fecha", e.FechaRegistro));

      return e with { Id = Convert.ToInt32(statement.ExecuteScalar()) };
    }

    public CodigoQr RegisterCodigoQr(SqlConnection connection, SqlTransaction transaction, CodigoQr qr)
    {
      string sql = """
        INSERT INTO CODIGOS_QR(
          ID_ESTABLECIMIENTO,
          TOKEN,
          ESTADO,
          FECHA_CREACION,
          FECHA_EXPIRACION)
        OUTPUT INSERTED.ID_QR
        VALUES (@establecimiento, @token, @estado, @creacion, @expiracion);
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@establecimiento", qr.IdEstablecimiento);
      statement.Parameters.AddWithValue("@token", qr.Token);
      statement.Parameters.AddWithValue("@estado", qr.Estado);
      statement.Parameters.Add(AgenciaImplRepository.Fecha("@creacion", qr.FechaCreacion));
      statement.Parameters.Add(AgenciaImplRepository.Fecha("@expiracion", qr.FechaExpiracion));

      return qr with { Id = Convert.ToInt32(statement.ExecuteScalar()) };
    }

    public CodigoQr? GetCodigoQrPorToken(SqlConnection connection, SqlTransaction? transaction, string token)
    {
      string sql = """
        SELECT
          q.ID_QR,
          q.ID_ESTABLECIMIENTO,
          q.TOKEN,
          q.ESTADO,
          q.FECHA_CREACION,
          q.FECHA_EXPIRACION
        FROM CODIGOS_QR q
        WHERE q.TOKEN = @token
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@token", token);

      using SqlDataReader result = statement.ExecuteReader();
      if (!result.Read())
        return null;

      return new CodigoQr(
        Convert.ToInt32(result["ID_QR"]),
        Convert.ToInt32(result["ID_ESTABLECIMIENTO"]),
        ((string)result["TOKEN"]).Trim(),
        (string)result["ESTADO"],
        result["FECHA_CREACION"] as DateTime? ?? DateTime.MinValue,
        result["FECHA_EXPIRACION"] as DateTime?
      );
    }

    public Establecimiento? GetEstablecimiento(SqlConnection connection, SqlTransaction? transaction, int id)
    {
      string sql = "SELECT " + COLUMNAS + ", NULL AS TOKEN_QR FROM ESTABLECIMIENTOS e WHERE e.ID_ESTABLECIMIENTO = @id";

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@id", id);

      using SqlDataReader result = statement.ExecuteReader();
      return result.Read() ? Leer(result) : null;
    }

    // La vigencia del QR se compara con la hora del servidor de la aplicación (RDS está en UTC).
    public List<Establecimiento> GetEstablecimientos()
    {
      string sql = "SELECT " + COLUMNAS + """
        ,
          (SELECT TOP 1 q.TOKEN
           FROM CODIGOS_QR q
           WHERE q.ID_ESTABLECIMIENTO = e.ID_ESTABLECIMIENTO
             AND q.ESTADO = 'ACTIVO'
             AND (q.FECHA_EXPIRACION IS NULL OR q.FECHA_EXPIRACION > @ahora)
           ORDER BY q.ID_QR DESC) AS TOKEN_QR
        FROM ESTABLECIMIENTOS e
        ORDER BY e.NOMBRE
      """;

      List<Establecimiento> establecimientos = new List<Establecimiento>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.Add(AgenciaImplRepository.Fecha("@ahora", DateTime.Now));
        connection.Open();

        using SqlDataReader result = statement.ExecuteReader();
        while (result.Read())
          establecimientos.Add(Leer(result));
      }

      return establecimientos;
    }

    private static bool Existe(SqlConnection connection, SqlTransaction transaction, string sql, string valor)
    {
      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@valor", valor);
      return statement.ExecuteScalar() != null;
    }

    private static Establecimiento Leer(SqlDataReader result)
    {
      return new Establecimiento(
        Convert.ToInt32(result["ID_ESTABLECIMIENTO"]),
        (string)result["NOMBRE"],
        (string)result["RUC"],
        result["DIRECCION"] as string ?? "",
        result["TELEFONO"] as string,
        result["CORREO"] as string,
        (string)result["ID_CUENTA_RECEPTORA"],
        (string)result["ESTADO"],
        result["ID_EMPLEADO_REGISTRO"] as string,
        result["FECHA_REGISTRO"] as DateTime?,
        (result["TOKEN_QR"] as string)?.Trim()
      );
    }
  }
}
