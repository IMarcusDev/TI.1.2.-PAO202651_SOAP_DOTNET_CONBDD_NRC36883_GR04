using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  public class ClienteImplRepository : ClienteRepository
  {
    // Número de error de SQL Server para claves duplicadas (PK o UNIQUE).
    private const int CLAVE_DUPLICADA = 2627;
    private const int CLAVE_DUPLICADA_UNICA = 2601;

    public override List<ClienteDTO> ConsultarClientes()
    {
      string sql = """
        SELECT
          u.ID_USUARIO,
          p.USERNAME_PERFIL,
          u.NOMBRE_USUARIO,
          u.APELLIDO_USUARIO,
          u.DIRECCION_USUARIO,
          u.DNI_USUARIO,
          u.ESTADO_USUARIO
        FROM USUARIOS u
        JOIN USUARIO_TIPOS t ON t.ID_TIPO_USUARIO = u.ID_TIPO_USUARIO
        LEFT JOIN PERFILES p ON p.ID_PERFIL = u.ID_USUARIO
        WHERE t.NOMBRE_TIPO_USUARIO = 'Cliente'
        ORDER BY u.ID_USUARIO;
      """;

      var clientes = new List<ClienteDTO>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          while (result.Read())
          {
            clientes.Add(new ClienteDTO
            {
              Cuenta = result.GetString(result.GetOrdinal("ID_USUARIO")),
              Usuario = result.IsDBNull(result.GetOrdinal("USERNAME_PERFIL")) ? "" : result.GetString(result.GetOrdinal("USERNAME_PERFIL")),
              Nombre = result.GetString(result.GetOrdinal("NOMBRE_USUARIO")),
              Apellido = result.GetString(result.GetOrdinal("APELLIDO_USUARIO")),
              Direccion = result.GetString(result.GetOrdinal("DIRECCION_USUARIO")),
              Dni = result.GetString(result.GetOrdinal("DNI_USUARIO")),
              Estado = result.GetString(result.GetOrdinal("ESTADO_USUARIO"))
            });
          }
        }
      }

      return clientes;
    }

    public override void RegistrarCliente(ClienteRegistro cliente)
    {
      using (SqlConnection connection = DBConfig.GetConnection())
      {
        connection.Open();

        using (SqlTransaction transaction = connection.BeginTransaction())
        {
          try
          {
            Ejecutar(connection, transaction, """
              INSERT INTO USUARIOS
                (ID_USUARIO, ID_TIPO_USUARIO, NOMBRE_USUARIO, APELLIDO_USUARIO, ESTADO_USUARIO, DIRECCION_USUARIO, DNI_USUARIO)
              VALUES
                (@cuenta,
                 (SELECT ID_TIPO_USUARIO FROM USUARIO_TIPOS WHERE NOMBRE_TIPO_USUARIO = 'Cliente'),
                 @nombre, @apellido, 'ACTIVO', @direccion, @dni);
              """,
              ("@cuenta", cliente.Cuenta), ("@nombre", cliente.Nombre), ("@apellido", cliente.Apellido),
              ("@direccion", cliente.Direccion), ("@dni", cliente.Dni));

            Ejecutar(connection, transaction, """
              INSERT INTO PERFILES (ID_PERFIL, USERNAME_PERFIL, PASSWORD_PERFIL)
              VALUES (@cuenta, @usuario, @hash);
              """,
              ("@cuenta", cliente.Cuenta), ("@usuario", cliente.Usuario), ("@hash", cliente.PasswordHash));

            Ejecutar(connection, transaction, """
              INSERT INTO CUENTAS (ID_CUENTA, ID_EMPLEADO_CREADOR, FECHA_CREACION_CUENTA, SALDO_CUENTA, ESTADO_CUENTA)
              VALUES (@cuenta, NULL, SYSDATETIME(), 0, 'ACTIVO');
              """,
              ("@cuenta", cliente.Cuenta));

            transaction.Commit();
          }
          catch (SqlException e) when (e.Number is CLAVE_DUPLICADA or CLAVE_DUPLICADA_UNICA)
          {
            transaction.Rollback();
            throw new Exception("Ya existe una cuenta, un usuario o un DNI con esos datos");
          }
          catch (Exception)
          {
            transaction.Rollback();
            throw;
          }
        }
      }
    }

    private static void Ejecutar(SqlConnection connection, SqlTransaction transaction, string sql, params (string Nombre, string Valor)[] parametros)
    {
      using (SqlCommand statement = new SqlCommand(sql, connection, transaction))
      {
        foreach (var (nombre, valor) in parametros)
          statement.Parameters.AddWithValue(nombre, valor);

        statement.ExecuteNonQuery();
      }
    }
  }
}
