using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Models.Repositories;

namespace WS_EUREKABANK_DOTNET_SOAP.Controllers
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Agencias del banco: el mapa público de agencias activas (ECUD7) y la administración de
  /// agencias por el empleado (ECUD9). El mapa no pide sesión y solo recibe agencias ACTIVA
  /// con coordenadas válidas; una agencia activa con coordenadas inválidas se excluye y se
  /// registra en el log del servidor solo con su código. Port del servidor Java.
  /// </summary>
  public class AgenciaController
  {
    private static readonly IAgenciaRepository agenciaRepo = new AgenciaImplRepository();

    public const string CODIGO_INVALIDO =
      "El código de agencia debe tener el formato AGE seguido de 3 dígitos (por ejemplo AGE001)";
    public const string CODIGO_DUPLICADO = "El código de agencia ya existe";
    public const string AGENCIA_NO_EXISTE = "La agencia no existe";
    public const string ESTADO_INVALIDO = "El estado debe ser ACTIVA o INACTIVA";
    public const string LATITUD_INVALIDA = "La latitud debe estar entre -90 y 90";
    public const string LONGITUD_INVALIDA = "La longitud debe estar entre -180 y 180";
    public const string COORDENADAS_CERO = "Las coordenadas no pueden ser 0, 0";
    public const string DECIMALES_INVALIDOS = "La {0} admite como máximo 7 decimales";
    public const int MAXIMO_DECIMALES = 7;

    private static readonly Regex CODIGO = new Regex("^AGE[0-9]{3}$");

    // Para escribir en el log del servidor; Program.cs lo asigna al iniciar.
    public static Action<string>? Log { get; set; }

    // --- Operaciones

    // Público, sin sesión.
    public static List<Agencia> ListarAgenciasActivas()
    {
      return AgenciasVisibles(PagoQrController.Leer(() => agenciaRepo.GetAgencias(Agencia.ACTIVA)));
    }

    // La agencia nueva queda ACTIVA y aparece en la siguiente consulta del mapa.
    public static Agencia RegistrarAgencia(
      Sesion? sesion, string? codigo, string? nombre, string? direccion, string? ciudad, string? provincia,
      string? telefono, string? correo, decimal? latitud, decimal? longitud, string? horario, string? servicios
    )
    {
      PagoQrController.AutorizarEmpleado(sesion);
      ValidarDatosAgencia(
        codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios
      );

      DateTime ahora = DateTime.Now;
      Agencia nueva = new Agencia(
        0, NormalizarCodigo(codigo), nombre!.Trim(), direccion!.Trim(), ciudad!.Trim(), provincia!.Trim(),
        Opcional(telefono), Opcional(correo), latitud, longitud, Opcional(horario), Opcional(servicios),
        Agencia.ACTIVA, sesion!.Codigo, ahora.AddTicks(-(ahora.Ticks % TimeSpan.TicksPerSecond))
      );

      return PagoQrController.EnTransaccion((connection, transaction) =>
      {
        if (agenciaRepo.ExisteCodigo(connection, transaction, nueva.Codigo))
          throw new Exception(CODIGO_DUPLICADO);
        try
        {
          return agenciaRepo.RegisterAgencia(connection, transaction, nueva);
        }
        catch (SqlException e) when (AgenciaImplRepository.EsDuplicado(e))
        {
          // Dos registros simultáneos con el mismo código: el segundo choca con la restricción UNIQUE.
          throw new Exception(CODIGO_DUPLICADO);
        }
      });
    }

    // Solo Empleado: todas las agencias, activas e inactivas.
    public static List<Agencia> ListarAgencias(Sesion? sesion)
    {
      PagoQrController.AutorizarEmpleado(sesion);
      return PagoQrController.Leer(() => agenciaRepo.GetAgencias(null));
    }

    public static Agencia CambiarEstadoAgencia(Sesion? sesion, string? codigo, string? estado)
    {
      PagoQrController.AutorizarEmpleado(sesion);
      string nuevoEstado = NormalizarEstado(estado);
      if (string.IsNullOrWhiteSpace(codigo))
        throw new Exception(AGENCIA_NO_EXISTE);
      string buscado = codigo.Trim().ToUpperInvariant();

      return PagoQrController.EnTransaccion((connection, transaction) =>
      {
        Agencia? a = agenciaRepo.GetAgenciaParaActualizar(connection, transaction, buscado);
        if (a == null)
          throw new Exception(AGENCIA_NO_EXISTE);
        agenciaRepo.ActualizarEstado(connection, transaction, a.Id, nuevoEstado);
        return a with { Estado = nuevoEstado };
      });
    }

    // --- Reglas (sin base de datos)

    // Latitud en [-90, 90], longitud en [-180, 180] y no las dos en 0 (valor típico de un dato sin cargar).
    public static bool CoordenadasValidas(decimal? latitud, decimal? longitud)
    {
      if (latitud == null || longitud == null)
        return false;
      if (Math.Abs(latitud.Value) > 90 || Math.Abs(longitud.Value) > 180)
        return false;
      return latitud.Value != 0 || longitud.Value != 0;
    }

    public static void ValidarCoordenadas(decimal? latitud, decimal? longitud)
    {
      if (latitud == null)
        throw new Exception(string.Format(PagoQrController.CAMPO_OBLIGATORIO, "latitud"));
      if (longitud == null)
        throw new Exception(string.Format(PagoQrController.CAMPO_OBLIGATORIO, "longitud"));
      if (Math.Abs(latitud.Value) > 90)
        throw new Exception(LATITUD_INVALIDA);
      if (Math.Abs(longitud.Value) > 180)
        throw new Exception(LONGITUD_INVALIDA);
      if (!CoordenadasValidas(latitud, longitud))
        throw new Exception(COORDENADAS_CERO);
      // Las columnas son DECIMAL(10,7): más decimales se redondearían en silencio.
      if (Decimales(latitud.Value) > MAXIMO_DECIMALES)
        throw new Exception(string.Format(DECIMALES_INVALIDOS, "latitud"));
      if (Decimales(longitud.Value) > MAXIMO_DECIMALES)
        throw new Exception(string.Format(DECIMALES_INVALIDOS, "longitud"));
    }

    // Devuelve el código sin espacios y en mayúsculas.
    public static string NormalizarCodigo(string? codigo)
    {
      if (string.IsNullOrWhiteSpace(codigo))
        throw new Exception(string.Format(PagoQrController.CAMPO_OBLIGATORIO, "código"));
      string normalizado = codigo.Trim().ToUpperInvariant();
      if (!CODIGO.IsMatch(normalizado))
        throw new Exception(CODIGO_INVALIDO);
      return normalizado;
    }

    public static string NormalizarEstado(string? estado)
    {
      string normalizado = (estado ?? "").Trim().ToUpperInvariant();
      if (normalizado != Agencia.ACTIVA && normalizado != Agencia.INACTIVA)
        throw new Exception(ESTADO_INVALIDO);
      return normalizado;
    }

    public static void ValidarDatosAgencia(
      string? codigo, string? nombre, string? direccion, string? ciudad, string? provincia, string? telefono,
      string? correo, decimal? latitud, decimal? longitud, string? horario, string? servicios
    )
    {
      NormalizarCodigo(codigo);
      PagoQrController.Obligatorio("nombre", nombre, 100);
      PagoQrController.Obligatorio("dirección", direccion, 200);
      PagoQrController.Obligatorio("ciudad", ciudad, 80);
      PagoQrController.Obligatorio("provincia", provincia, 80);
      PagoQrController.Largo("teléfono", telefono, 20);
      PagoQrController.Largo("correo", correo, 120);
      PagoQrController.Largo("horario", horario, 150);
      PagoQrController.Largo("servicios", servicios, 500);

      if (Opcional(correo) != null && !PagoQrController.CORREO.IsMatch(correo!.Trim()))
        throw new Exception(PagoQrController.CORREO_INVALIDO);
      ValidarCoordenadas(latitud, longitud);
    }

    // Lo que ve el mapa: solo agencias ACTIVA con coordenadas válidas. Las activas con
    // coordenadas inválidas se registran (solo el código, nunca coordenadas).
    public static List<Agencia> AgenciasVisibles(List<Agencia> agencias)
    {
      List<Agencia> visibles = new List<Agencia>();
      foreach (Agencia a in agencias)
      {
        if (a.Estado != Agencia.ACTIVA)
          continue;
        if (CoordenadasValidas(a.Latitud, a.Longitud))
          visibles.Add(a);
        else
          Log?.Invoke("Agencia " + a.Codigo + " excluida del mapa: coordenadas inválidas");
      }
      return visibles;
    }

    // --- Apoyo

    // Decimales significativos (sin ceros a la derecha).
    private static int Decimales(decimal valor)
    {
      // Dividir entre 1.000… quita los ceros a la derecha sin cambiar el valor.
      return (valor / 1.0000000000000000000000000000m).Scale;
    }

    private static string? Opcional(string? valor)
    {
      return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }
  }
}
