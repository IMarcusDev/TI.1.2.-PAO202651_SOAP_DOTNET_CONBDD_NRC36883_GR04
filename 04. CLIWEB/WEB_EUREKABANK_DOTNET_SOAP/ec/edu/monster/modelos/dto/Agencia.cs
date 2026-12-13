namespace ec.edu.monster.modelos.dto;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Agency as the server sends it (ECUD7 and ECUD9). Texts arrive trimmed and never null; the
/// coordinates are kept as the server wrote them (e.g. -0.2201640) and parsed only when needed.
/// The public list (listarAgenciasActivas) fills only the public fields: no state, employee or date.
/// </summary>
public record Agencia(
    string Codigo,
    string Nombre,
    string Direccion,
    string Ciudad,
    string Provincia,
    string Telefono,
    string Correo,
    string Latitud,
    string Longitud,
    string Horario,
    string Servicios,
    string Estado = "",
    string EmpleadoRegistro = "",
    string FechaRegistro = "")
{
    public const string Activa_ = "ACTIVA";
    public const string Inactiva = "INACTIVA";

    public bool Activa => Estado == Activa_;

    public decimal? LatitudNumero => Formatos.Decimal(Latitud);
    public decimal? LongitudNumero => Formatos.Decimal(Longitud);

    /// <summary>MAP12: both coordinates present, within range and not the 0, 0 of data never loaded.</summary>
    public bool TieneCoordenadasValidas()
    {
        if (LatitudNumero is not decimal latitud || LongitudNumero is not decimal longitud)
            return false;
        if (Math.Abs(latitud) > 90 || Math.Abs(longitud) > 180)
            return false;
        return latitud != 0 || longitud != 0;
    }
}

// revisado y aprobado por Marcos Escobar
/// <summary>Result of listarAgencias or listarAgenciasActivas.</summary>
public record ListaAgencias(bool Ok, string Mensaje, IReadOnlyList<Agencia> Agencias, bool SesionExpirada = false)
{
    public bool SinAgencias => Agencias.Count == 0;

    public static ListaAgencias Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, [], sesionExpirada);
}

// revisado y aprobado por Marcos Escobar
/// <summary>Result of registrarAgencia or cambiarEstadoAgencia: the agency as it was stored.</summary>
public record ResultadoAgencia(bool Ok, string Mensaje, Agencia? Agencia, bool SesionExpirada = false)
{
    public static ResultadoAgencia Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, null, sesionExpirada);
}
