using Microsoft.Data.SqlClient;
using WS_EUREKABANK_DOTNET_SOAP.Config;
using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Services;

namespace WS_EUREKABANK_DOTNET_SOAP.Pruebas
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Banco en memoria para probar MovimientoController sin SQL Server: implementa los
  /// repositorios y ejecuta las transacciones en memoria (un error deshace saldos, movimientos
  /// y conversiones). Las cuentas son las del seed multimoneda (migración 005). Al crearlo se
  /// instala; Dispose lo quita.
  /// </summary>
  public sealed class BancoEnMemoria
    : IMovimientoRepository, ICuentaRepository, ILoginRepository, IConversionRepository,
      DBConfig.ITransaccionesPrueba, IDisposable
  {
    public const string EMPLEADO = "cajero";
    public const string USD = "00200004";
    public const string EUR = "00200001";
    public const string JPY = "00200002";
    public const string RUB = "00200003";
    public const string USD_2 = "00100001";
    public const string ANULADA = "00100003";

    public readonly Dictionary<string, Cuenta> Cuentas = new();
    private readonly Dictionary<string, string> claves = new();
    public readonly List<Movimiento> Movimientos = new();
    public readonly List<Conversion> Conversiones = new();
    public int Commits { get; private set; }
    public int Rollbacks { get; private set; }

    public BancoEnMemoria()
    {
      Cuenta(USD, 480.00, "ACTIVO", "USD", "777777");
      Cuenta(EUR, 267.25, "ACTIVO", "EUR", "333333");
      Cuenta(JPY, 30000, "ACTIVO", "JPY", "444444");
      Cuenta(RUB, 15000.00, "ACTIVO", "RUB", "555555");
      Cuenta(USD_2, 500.00, "ACTIVO", "USD", "123456");
      Cuenta(ANULADA, 0, "ANULADO", "USD", "111111");

      MovimientoController.UsarRepositorios(this, this, this, this);
      DBConfig.TransaccionesPrueba = this;
    }

    public void Dispose()
    {
      MovimientoController.RestaurarRepositorios();
      DBConfig.TransaccionesPrueba = null;
    }

    private void Cuenta(string id, double saldo, string estado, string moneda, string clave)
    {
      Cuentas[id] = new Cuenta { Id = id, Saldo = saldo, Estado = estado, Moneda = moneda };
      claves[id] = clave;
    }

    public double Saldo(string id) => Cuentas[id].Saldo;

    /// <summary>Tasas falsas del seed: nunca se llama a Frankfurter.</summary>
    public static ProveedorFalso Tasas() => ProveedorFalso.PorPar(new Dictionary<string, decimal>
    {
      ["USD/EUR"] = 0.8625m,
      ["EUR/JPY"] = 174.47m,
      ["JPY/USD"] = 0.0064m,
      ["RUB/USD"] = 0.012104m,
      ["EUR/USD"] = 1.1594m
    });

    // --- Transacciones en memoria

    public T Ejecutar<T>(Func<SqlConnection, SqlTransaction, T> operacion)
    {
      var saldos = Cuentas.ToDictionary(c => c.Key, c => c.Value.Saldo);
      int movimientos = Movimientos.Count;
      int conversiones = Conversiones.Count;
      try
      {
        T resultado = operacion(null!, null!);
        Commits++;
        return resultado;
      }
      catch
      {
        Rollbacks++;
        foreach (var (id, saldo) in saldos)
          Cuentas[id].Saldo = saldo;
        Movimientos.RemoveRange(movimientos, Movimientos.Count - movimientos);
        Conversiones.RemoveRange(conversiones, Conversiones.Count - conversiones);
        throw;
      }
    }

    private static Cuenta? Copia(Cuenta? c) =>
      c == null ? null : new Cuenta { Id = c.Id, Saldo = c.Saldo, Estado = c.Estado, Moneda = c.Moneda };

    // --- ICuentaRepository

    public Cuenta GetCuenta(string id) => Copia(Cuentas.GetValueOrDefault(id)) ?? throw new Exception("Cuenta no encontrada");

    public Cuenta? GetCuentaParaActualizar(SqlConnection connection, SqlTransaction transaction, string id) =>
      Copia(Cuentas.GetValueOrDefault(id));

    public Cuenta UpdateCuenta(SqlConnection connection, SqlTransaction transaction, Cuenta c)
    {
      Cuentas[c.Id].Saldo = c.Saldo;
      return c;
    }

    // --- IMovimientoRepository

    public List<Movimiento> GetMovimientosByUserId(string id) =>
      Movimientos.Where(m => m.CuentaOrigen == id || m.CuentaDestino == id).ToList();

    public Movimiento RegisterMovimiento(SqlConnection connection, SqlTransaction transaction, Movimiento m)
    {
      m.Id = (100 + Movimientos.Count).ToString();
      Movimientos.Add(m);
      return m;
    }

    public bool ExisteTipoMovimiento(SqlConnection connection, SqlTransaction transaction, string nombre) => true;

    // --- IConversionRepository

    public void RegistrarConversion(SqlConnection connection, SqlTransaction transaction, Conversion c) => Conversiones.Add(c);

    // --- ILoginRepository

    public Perfil GetPerfil(string username) => throw new Exception("No usado en estas pruebas");

    public Usuario GetUsuario(string id)
    {
      if (id == EMPLEADO)
        return new Usuario { Id = id, Nombre = "Cajero", Estado = "ACTIVO", Tipo = "Empleado" };
      if (Cuentas.ContainsKey(id))
        return new Usuario { Id = id, Nombre = "Titular " + id, Estado = "ACTIVO", Tipo = "Cliente" };
      throw new Exception("El usuario no existe");
    }

    public Perfil GetPerfilById(string id)
    {
      if (!claves.TryGetValue(id, out string? clave))
        throw new Exception("El perfil no existe");
      return new Perfil { Id = id, Username = id, PasswordHash = HashService.HashPassword(clave) };
    }
  }
}
