namespace WS_EUREKABANK_DOTNET_SOAP.Models.Data
{
  /// <summary>
  /// Datos para dar de alta a un cliente. La clave ya llega como hash SHA-256.
  /// En esta base el ID del cliente y el de su perfil son el número de cuenta.
  /// </summary>
  public class ClienteRegistro
  {
    public string Cuenta { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Dni { get; set; } = "";
  }
}
