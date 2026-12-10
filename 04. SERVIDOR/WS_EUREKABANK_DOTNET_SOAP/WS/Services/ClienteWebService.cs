using System.Text.RegularExpressions;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  public class ClienteWebService : IClienteWebService
  {
    private const string NO_PERMITIDA = "Operación no permitida para su perfil";
    private const string TOKEN_INVALIDO = "Token inválido o sesión expirada";
    private const int CLAVE_MINIMA = 6;

    private static readonly Regex CUENTA = new Regex(@"^\d{1,30}$");
    private static readonly Regex USUARIO = new Regex(@"^[A-Za-z0-9_]{3,50}$");
    private static readonly Regex DNI = new Regex(@"^\d{1,20}$");

    private readonly ClienteRepository _clientes;

    public ClienteWebService(ClienteRepository clientes)
    {
      _clientes = clientes;
    }

    public ConsultaClientesResponseDTO ConsultarClientes(string token)
    {
      var sesion = TokenService.GetSesion(token);
      if (sesion == null)
        return new ConsultaClientesResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = TOKEN_INVALIDO };
      if (sesion.EsCliente)
        return new ConsultaClientesResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = NO_PERMITIDA };

      try
      {
        return new ConsultaClientesResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de clientes exitosa",
          Clientes = _clientes.ConsultarClientes()
        };
      }
      catch (Exception)
      {
        return new ConsultaClientesResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = "No se pudieron consultar los clientes" };
      }
    }

    public RegistrarClienteResponseDTO RegistrarCliente(
      string token, string cuenta, string usuario, string clave,
      string nombre, string apellido, string direccion, string dni)
    {
      var sesion = TokenService.GetSesion(token);
      if (sesion == null)
        return Error(TOKEN_INVALIDO);
      if (sesion.EsCliente)
        return Error(NO_PERMITIDA);

      string? problema = Validar(cuenta, usuario, clave, nombre, apellido, direccion, dni);
      if (problema != null)
        return Error(problema);

      try
      {
        _clientes.RegistrarCliente(new ClienteRegistro
        {
          Cuenta = cuenta.Trim(),
          Usuario = usuario.Trim(),
          PasswordHash = HashService.HashPassword(clave),
          Nombre = nombre.Trim(),
          Apellido = apellido.Trim(),
          Direccion = direccion.Trim(),
          Dni = dni.Trim()
        });

        return new RegistrarClienteResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Cliente registrado correctamente",
          NumeroCuenta = cuenta.Trim()
        };
      }
      catch (Exception e)
      {
        return Error(e.Message);
      }
    }

    private static string? Validar(string cuenta, string usuario, string clave,
      string nombre, string apellido, string direccion, string dni)
    {
      if (!CUENTA.IsMatch(cuenta?.Trim() ?? ""))
        return "El número de cuenta debe tener solo dígitos";
      if (!USUARIO.IsMatch(usuario?.Trim() ?? ""))
        return "El usuario debe tener entre 3 y 50 letras, números o guiones bajos";
      if ((clave ?? "").Length < CLAVE_MINIMA)
        return $"La clave debe tener al menos {CLAVE_MINIMA} caracteres";
      if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(apellido))
        return "El nombre y el apellido son obligatorios";
      if (string.IsNullOrWhiteSpace(direccion))
        return "La dirección es obligatoria";
      if (!DNI.IsMatch(dni?.Trim() ?? ""))
        return "El DNI debe tener solo dígitos";
      return null;
    }

    private static RegistrarClienteResponseDTO Error(string mensaje) => new RegistrarClienteResponseDTO
    {
      Estado = EstadosEnum.ERROR,
      Mensaje = mensaje
    };
  }
}
