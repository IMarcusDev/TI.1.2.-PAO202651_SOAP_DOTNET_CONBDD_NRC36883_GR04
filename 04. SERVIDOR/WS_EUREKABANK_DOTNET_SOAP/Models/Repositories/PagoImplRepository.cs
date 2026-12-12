using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Repositories
{
  // revisado y aprobado por Marcos Escobar
  public class PagoImplRepository : IPagoRepository
  {
    // Pago con el nombre, RUC y cuenta receptora de su establecimiento. {0} = TOP n opcional.
    private const string CONSULTA = """
        SELECT {0}
          p.ID_PAGO,
          p.REFERENCIA,
          p.ID_CUENTA_ORIGEN,
          p.ID_ESTABLECIMIENTO,
          e.NOMBRE,
          e.RUC,
          e.ID_CUENTA_RECEPTORA,
          p.ID_QR,
          p.IMPORTE,
          p.MONEDA,
          p.ESTADO,
          p.CLAVE_IDEMPOTENCIA,
          p.ID_MOVIMIENTO,
          p.FECHA_PAGO,
          p.ANULADO_POR,
          p.MOTIVO_ANULACION,
          p.FECHA_ANULACION,
          p.ID_MOVIMIENTO_ANULACION
        FROM PAGOS p
        JOIN ESTABLECIMIENTOS e ON e.ID_ESTABLECIMIENTO = p.ID_ESTABLECIMIENTO
      """;

    public Pago? GetPagoPorClave(string claveIdempotencia)
    {
      return BuscarUno(string.Format(CONSULTA, "") + " WHERE p.CLAVE_IDEMPOTENCIA = @valor", claveIdempotencia);
    }

    public Pago? GetPagoPorReferencia(string referencia)
    {
      return BuscarUno(string.Format(CONSULTA, "") + " WHERE p.REFERENCIA = @valor", referencia);
    }

    public Pago? GetPagoParaActualizar(SqlConnection connection, SqlTransaction transaction, string referencia)
    {
      // Solo se bloquea la fila de PAGOS: bloquear también la del establecimiento chocaría con
      // un pago simultáneo cuyo INSERT revisa la clave foránea de esa fila.
      using (SqlCommand bloqueo = new SqlCommand(
        "SELECT ID_PAGO FROM PAGOS WITH (UPDLOCK, ROWLOCK) WHERE REFERENCIA = @valor", connection, transaction
      ))
      {
        bloqueo.Parameters.AddWithValue("@valor", referencia);
        if (bloqueo.ExecuteScalar() == null)
          return null;
      }

      using SqlCommand statement = new SqlCommand(
        string.Format(CONSULTA, "") + " WHERE p.REFERENCIA = @valor", connection, transaction
      );
      statement.Parameters.AddWithValue("@valor", referencia);

      using SqlDataReader result = statement.ExecuteReader();
      return result.Read() ? Leer(result) : null;
    }

    public Pago RegisterPago(SqlConnection connection, SqlTransaction transaction, Pago p)
    {
      string sql = """
        INSERT INTO PAGOS(
          REFERENCIA,
          ID_CUENTA_ORIGEN,
          ID_ESTABLECIMIENTO,
          ID_QR,
          IMPORTE,
          MONEDA,
          ESTADO,
          CLAVE_IDEMPOTENCIA,
          ID_MOVIMIENTO,
          FECHA_PAGO)
        OUTPUT INSERTED.ID_PAGO
        VALUES (@referencia, @origen, @establecimiento, @qr, @importe, @moneda, @estado, @clave, @movimiento, @fecha);
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@referencia", p.Referencia);
      statement.Parameters.AddWithValue("@origen", p.CuentaOrigen);
      statement.Parameters.AddWithValue("@establecimiento", p.IdEstablecimiento);
      statement.Parameters.AddWithValue("@qr", p.IdQr);
      statement.Parameters.Add(CuentaImplRepository.Importe("@importe", (double)p.Importe));
      statement.Parameters.AddWithValue("@moneda", p.Moneda);
      statement.Parameters.AddWithValue("@estado", p.Estado);
      statement.Parameters.AddWithValue("@clave", p.ClaveIdempotencia);
      statement.Parameters.AddWithValue("@movimiento", p.IdMovimiento);
      statement.Parameters.Add(AgenciaImplRepository.Fecha("@fecha", p.FechaPago));

      return p with { Id = Convert.ToInt32(statement.ExecuteScalar()) };
    }

    public void AnularPago(
      SqlConnection connection, SqlTransaction transaction, int idPago, string anuladoPor, string motivo,
      DateTime fecha, int idMovimientoAnulacion
    )
    {
      string sql = """
        UPDATE PAGOS
        SET ESTADO = 'ANULADO',
          ANULADO_POR = @anuladoPor,
          MOTIVO_ANULACION = @motivo,
          FECHA_ANULACION = @fecha,
          ID_MOVIMIENTO_ANULACION = @movimiento
        WHERE ID_PAGO = @id AND ESTADO = 'PAGADO'
      """;

      using SqlCommand statement = new SqlCommand(sql, connection, transaction);
      statement.Parameters.AddWithValue("@anuladoPor", anuladoPor);
      statement.Parameters.AddWithValue("@motivo", motivo);
      statement.Parameters.Add(AgenciaImplRepository.Fecha("@fecha", fecha));
      statement.Parameters.AddWithValue("@movimiento", idMovimientoAnulacion);
      statement.Parameters.AddWithValue("@id", idPago);

      if (statement.ExecuteNonQuery() == 0)
        throw new Exception("No se pudo anular el pago");
    }

    public List<Pago> GetPagos(string? cuenta, int limite)
    {
      string sql = string.Format(CONSULTA, "TOP (@limite)")
        + (cuenta == null ? "" : " WHERE p.ID_CUENTA_ORIGEN = @cuenta")
        + " ORDER BY p.FECHA_PAGO DESC, p.ID_PAGO DESC";

      List<Pago> pagos = new List<Pago>();

      using (SqlConnection connection = DBConfig.GetConnection())
      using (SqlCommand statement = new SqlCommand(sql, connection))
      {
        statement.Parameters.AddWithValue("@limite", limite);
        if (cuenta != null)
          statement.Parameters.AddWithValue("@cuenta", cuenta);

        connection.Open();

        using SqlDataReader result = statement.ExecuteReader();
        while (result.Read())
          pagos.Add(Leer(result));
      }

      return pagos;
    }

    private static Pago? BuscarUno(string sql, string valor)
    {
      using SqlConnection connection = DBConfig.GetConnection();
      using SqlCommand statement = new SqlCommand(sql, connection);
      statement.Parameters.AddWithValue("@valor", valor);

      connection.Open();

      using SqlDataReader result = statement.ExecuteReader();
      return result.Read() ? Leer(result) : null;
    }

    private static Pago Leer(SqlDataReader result)
    {
      return new Pago(
        Convert.ToInt32(result["ID_PAGO"]),
        (string)result["REFERENCIA"],
        (string)result["ID_CUENTA_ORIGEN"],
        Convert.ToInt32(result["ID_ESTABLECIMIENTO"]),
        (string)result["NOMBRE"],
        (string)result["RUC"],
        (string)result["ID_CUENTA_RECEPTORA"],
        Convert.ToInt32(result["ID_QR"]),
        Convert.ToDecimal(result["IMPORTE"]),
        ((string)result["MONEDA"]).Trim(),
        (string)result["ESTADO"],
        (string)result["CLAVE_IDEMPOTENCIA"],
        Convert.ToInt32(result["ID_MOVIMIENTO"]),
        result["FECHA_PAGO"] as DateTime?,
        result["ANULADO_POR"] as string,
        result["MOTIVO_ANULACION"] as string,
        result["FECHA_ANULACION"] as DateTime?,
        result["ID_MOVIMIENTO_ANULACION"] as int?
      );
    }
  }
}
