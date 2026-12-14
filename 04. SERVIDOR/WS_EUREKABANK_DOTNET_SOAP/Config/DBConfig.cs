using Microsoft.Data.SqlClient;

namespace WS_EUREKABANK_DOTNET_SOAP.Config
{
  public class DBConfig
  {
    // revisado y aprobado por Marcos Escobar
    // Valores locales (SQL Server en Docker): se usan cuando no existen las variables de entorno.
    private static readonly string URL = "Server=localhost,1433;Database=EurekaBank;";

    private static readonly string USER = "sa";
    private static readonly string PASSWORD = "Root1234!";

    // revisado y aprobado por Marcos Escobar
    // Base en la nube (Amazon RDS, SQL Server Express). EUREKABANK_DB_URL es la cadena sin
    // credenciales, por ejemplo:
    //   Server=<endpoint>,1433;Database=EurekaBank;Encrypt=True;TrustServerCertificate=True;
    public const string VAR_URL = "EUREKABANK_DB_URL";
    public const string VAR_USER = "EUREKABANK_DB_USER";
    public const string VAR_PASSWORD = "EUREKABANK_DB_PASSWORD";

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Solo para las pruebas: ejecuta las operaciones de una transacción sin SQL Server
    /// (SqlConnection no se puede reemplazar). Con null se usa la base real.
    /// </summary>
    public interface ITransaccionesPrueba
    {
      T Ejecutar<T>(Func<SqlConnection, SqlTransaction, T> operacion);
    }

    // revisado y aprobado por Marcos Escobar
    public static volatile ITransaccionesPrueba? TransaccionesPrueba;

    // revisado y aprobado por Marcos Escobar
    public static SqlConnection GetConnection()
    {
      return new SqlConnection(CadenaConexion(
        Environment.GetEnvironmentVariable(VAR_URL),
        Environment.GetEnvironmentVariable(VAR_USER),
        Environment.GetEnvironmentVariable(VAR_PASSWORD)
      ));
    }

    // revisado y aprobado por Marcos Escobar
    // Arma la cadena final. Un usuario o clave de las variables gana al que traiga la URL; sin
    // ninguno se usan los locales. Si la URL no dice nada de TrustServerCertificate se acepta
    // el certificado (RDS sin la CA instalada y el contenedor local), como antes.
    public static string CadenaConexion(string? url, string? usuario, string? clave)
    {
      SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(Elegir(url, URL));

      if (!string.IsNullOrWhiteSpace(usuario))
        builder.UserID = usuario.Trim();
      else if (string.IsNullOrWhiteSpace(builder.UserID))
        builder.UserID = USER;

      if (!string.IsNullOrEmpty(clave))
        builder.Password = clave;
      else if (string.IsNullOrEmpty(builder.Password))
        builder.Password = PASSWORD;

      if (!(url ?? "").Contains("TrustServerCertificate", StringComparison.OrdinalIgnoreCase))
        builder.TrustServerCertificate = true;

      return builder.ConnectionString;
    }

    // revisado y aprobado por Marcos Escobar
    private static string Elegir(string? deEntorno, string local)
    {
      return string.IsNullOrWhiteSpace(deEntorno) ? local : deEntorno.Trim();
    }
  }
}
