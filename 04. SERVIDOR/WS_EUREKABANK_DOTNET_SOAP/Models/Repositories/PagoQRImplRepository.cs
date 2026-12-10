using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  public class PagoQRImplRepository : PagoQRRepository
  {
    public override List<Establecimiento> ConsultarEstablecimientos()
    {
      string sql = """
        SELECT ID_ESTABLECIMIENTO, NOMBRE_COMERCIAL, ACTIVO, ID_CUENTA_RECEPTORA
        FROM ESTABLECIMIENTOS
        ORDER BY ID_ESTABLECIMIENTO;
      """;

      var establecimientos = new List<Establecimiento>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          while (result.Read())
            establecimientos.Add(LeerEstablecimiento(result));
        }
      }

      return establecimientos;
    }

    public override Establecimiento? GetEstablecimiento(int id)
    {
      string sql = """
        SELECT ID_ESTABLECIMIENTO, NOMBRE_COMERCIAL, ACTIVO, ID_CUENTA_RECEPTORA
        FROM ESTABLECIMIENTOS
        WHERE ID_ESTABLECIMIENTO = @id;
      """;

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.AddWithValue("@id", id);
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          return result.Read() ? LeerEstablecimiento(result) : null;
        }
      }
    }

    public override SolicitudPagoQR InsertSolicitud(string token, int idEstablecimiento, decimal importe, int minutosVigencia)
    {
      string sql = """
        INSERT INTO SOLICITUDES_PAGO_QR(TOKEN, ID_ESTABLECIMIENTO, IMPORTE, FECHA_EXPIRACION)
        OUTPUT INSERTED.ID_SOLICITUD, INSERTED.FECHA_CREACION, INSERTED.FECHA_EXPIRACION, INSERTED.ESTADO
        VALUES (@token, @idEstablecimiento, @importe, DATEADD(MINUTE, @minutos, GETDATE()));
      """;

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.AddWithValue("@token", token);
        statement.Parameters.AddWithValue("@idEstablecimiento", idEstablecimiento);
        statement.Parameters.AddWithValue("@importe", importe);
        statement.Parameters.AddWithValue("@minutos", minutosVigencia);
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          if (!result.Read())
            throw new Exception("No se pudo crear la solicitud QR");

          return new SolicitudPagoQR
          {
            Id = result.GetInt32(0),
            Token = token,
            IdEstablecimiento = idEstablecimiento,
            Importe = importe,
            FechaCreacion = result.GetDateTime(1),
            FechaExpiracion = result.GetDateTime(2),
            Estado = result.GetString(3),
            Vigente = true
          };
        }
      }
    }

    public override SolicitudPagoQR? GetSolicitudByToken(string token)
    {
      string sql = """
        SELECT
          s.ID_SOLICITUD, s.TOKEN, s.ID_ESTABLECIMIENTO, e.NOMBRE_COMERCIAL, e.ACTIVO,
          e.ID_CUENTA_RECEPTORA, s.IMPORTE, s.FECHA_CREACION, s.FECHA_EXPIRACION, s.ESTADO,
          CASE WHEN s.FECHA_EXPIRACION > GETDATE() THEN 1 ELSE 0 END AS VIGENTE
        FROM SOLICITUDES_PAGO_QR s
        JOIN ESTABLECIMIENTOS e ON e.ID_ESTABLECIMIENTO = s.ID_ESTABLECIMIENTO
        WHERE s.TOKEN = @token;
      """;

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.AddWithValue("@token", token);
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          return result.Read() ? LeerSolicitud(result) : null;
        }
      }
    }

    public override SolicitudPagoQR? GetSolicitudParaPagar(SqlConnection connection, SqlTransaction transaction, string token)
    {
      // UPDLOCK: otro pago del mismo QR espera aquí hasta que esta transacción termine (RQ08)
      string sql = """
        SELECT
          s.ID_SOLICITUD, s.TOKEN, s.ID_ESTABLECIMIENTO, e.NOMBRE_COMERCIAL, e.ACTIVO,
          e.ID_CUENTA_RECEPTORA, s.IMPORTE, s.FECHA_CREACION, s.FECHA_EXPIRACION, s.ESTADO,
          CASE WHEN s.FECHA_EXPIRACION > GETDATE() THEN 1 ELSE 0 END AS VIGENTE
        FROM SOLICITUDES_PAGO_QR s WITH (UPDLOCK, ROWLOCK)
        JOIN ESTABLECIMIENTOS e ON e.ID_ESTABLECIMIENTO = s.ID_ESTABLECIMIENTO
        WHERE s.TOKEN = @token;
      """;

      using (SqlCommand statement = new SqlCommand(sql, connection, transaction))
      {
        statement.Parameters.AddWithValue("@token", token);

        using (SqlDataReader result = statement.ExecuteReader())
        {
          return result.Read() ? LeerSolicitud(result) : null;
        }
      }
    }

    public override void MarcarConfirmada(SqlConnection connection, SqlTransaction transaction, int idSolicitud)
    {
      string sql = """
        UPDATE SOLICITUDES_PAGO_QR
        SET ESTADO = 'CONFIRMADO'
        WHERE ID_SOLICITUD = @id AND ESTADO = 'PENDIENTE';
      """;

      using (SqlCommand statement = new SqlCommand(sql, connection, transaction))
      {
        statement.Parameters.AddWithValue("@id", idSolicitud);

        if (statement.ExecuteNonQuery() != 1)
          throw new Exception("No se pudo confirmar la solicitud QR");
      }
    }

    public override PagoQR InsertPago(SqlConnection connection, SqlTransaction transaction, PagoQR pago)
    {
      string sql = """
        INSERT INTO PAGOS_QR(ID_SOLICITUD, CUENTA_ORIGEN, CUENTA_DESTINO, IMPORTE)
        OUTPUT INSERTED.ID_PAGO, INSERTED.REFERENCIA, INSERTED.FECHA_PAGO, INSERTED.ESTADO
        VALUES (@idSolicitud, @cuentaOrigen, @cuentaDestino, @importe);
      """;

      using (SqlCommand statement = new SqlCommand(sql, connection, transaction))
      {
        statement.Parameters.AddWithValue("@idSolicitud", pago.IdSolicitud);
        statement.Parameters.AddWithValue("@cuentaOrigen", pago.CuentaOrigen);
        statement.Parameters.AddWithValue("@cuentaDestino", pago.CuentaDestino);
        statement.Parameters.AddWithValue("@importe", pago.Importe);

        using (SqlDataReader result = statement.ExecuteReader())
        {
          // Se lee hasta el final: un error de un trigger o de la base llega en esa lectura
          // y así la transacción no se confirma con el pago a medias.
          bool registrado = false;
          while (result.Read())
          {
            pago.Id = result.GetInt32(0);
            pago.Referencia = result.GetGuid(1);
            pago.FechaPago = result.GetDateTime(2);
            pago.Estado = result.GetString(3);
            registrado = true;
          }

          if (!registrado)
            throw new Exception("No se pudo registrar el pago QR");
          return pago;
        }
      }
    }

    public override List<PagoQR> ConsultarPagosPorCuenta(string cuenta)
    {
      string sql = """
        SELECT p.ID_PAGO, p.REFERENCIA, e.NOMBRE_COMERCIAL, p.CUENTA_ORIGEN, p.CUENTA_DESTINO,
               p.IMPORTE, p.FECHA_PAGO, p.ESTADO
        FROM PAGOS_QR p
        JOIN SOLICITUDES_PAGO_QR s ON s.ID_SOLICITUD = p.ID_SOLICITUD
        JOIN ESTABLECIMIENTOS e ON e.ID_ESTABLECIMIENTO = s.ID_ESTABLECIMIENTO
        WHERE p.CUENTA_ORIGEN = @cuenta
        ORDER BY p.ID_PAGO;
      """;

      var pagos = new List<PagoQR>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.AddWithValue("@cuenta", cuenta);
        connection.Open();

        using (SqlDataReader result = statement.ExecuteReader())
        {
          while (result.Read())
          {
            pagos.Add(new PagoQR
            {
              Id = result.GetInt32(0),
              Referencia = result.GetGuid(1),
              Comercio = result.GetString(2),
              CuentaOrigen = result.GetString(3),
              CuentaDestino = result.GetString(4),
              Importe = result.GetDecimal(5),
              FechaPago = result.GetDateTime(6),
              Estado = result.GetString(7)
            });
          }
        }
      }

      return pagos;
    }

    private static Establecimiento LeerEstablecimiento(SqlDataReader result) => new Establecimiento
    {
      Id = result.GetInt32(0),
      Nombre = result.GetString(1),
      Activo = result.GetBoolean(2),
      CuentaReceptora = result.GetString(3)
    };

    private static SolicitudPagoQR LeerSolicitud(SqlDataReader result) => new SolicitudPagoQR
    {
      Id = result.GetInt32(0),
      Token = result.GetString(1),
      IdEstablecimiento = result.GetInt32(2),
      Comercio = result.GetString(3),
      EstablecimientoActivo = result.GetBoolean(4),
      CuentaReceptora = result.GetString(5),
      Importe = result.GetDecimal(6),
      FechaCreacion = result.GetDateTime(7),
      FechaExpiracion = result.GetDateTime(8),
      Estado = result.GetString(9),
      Vigente = result.GetInt32(10) == 1
    };
  }
}
