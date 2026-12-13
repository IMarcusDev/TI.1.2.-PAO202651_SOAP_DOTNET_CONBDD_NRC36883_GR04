using System.Globalization;
using System.Text.RegularExpressions;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Validation of the agency registration form (ECUD9), with the same rules and messages as the
/// server so the user sees every problem at once. The server validates again. Errors and typed
/// values are kept per field name so the view can show them under each input; the coordinates
/// accept a comma as decimal separator.
/// </summary>
public sealed partial class AgenciaForm
{
    public const string CodigoInvalido =
        "El código de agencia debe tener el formato AGE seguido de 3 dígitos (por ejemplo AGE001)";
    public const string CoordenadasCero = "Las coordenadas no pueden ser 0, 0";

    // The columns are DECIMAL(10,7)
    private const int MaximoDecimales = 7;

    private readonly Dictionary<string, string> _errores = [];
    private readonly Dictionary<string, string> _valores = [];

    public AgenciaForm(string? codigo, string? nombre, string? direccion, string? ciudad, string? provincia,
        string? telefono, string? correo, string? latitud, string? longitud, string? horario, string? servicios)
    {
        string limpio = Limpiar("codigo", codigo);
        if (limpio.Length == 0)
            _errores["codigo"] = "Ingrese el código de la agencia";
        else if (!PatronCodigo().IsMatch(limpio.ToUpperInvariant()))
            _errores["codigo"] = CodigoInvalido;

        Requerido("nombre", nombre, "Ingrese el nombre de la agencia", 100, "El nombre debe tener como máximo 100 caracteres");
        Requerido("direccion", direccion, "Ingrese la dirección", 200, "La dirección debe tener como máximo 200 caracteres");
        Requerido("ciudad", ciudad, "Ingrese la ciudad", 80, "La ciudad debe tener como máximo 80 caracteres");
        Requerido("provincia", provincia, "Ingrese la provincia", 80, "La provincia debe tener como máximo 80 caracteres");
        Opcional("telefono", telefono, 20, "El teléfono debe tener como máximo 20 caracteres");
        if (Opcional("correo", correo, 120, "El correo debe tener como máximo 120 caracteres")
            && _valores["correo"].Length > 0 && !PatronCorreo().IsMatch(_valores["correo"]))
            _errores["correo"] = "El correo electrónico no es válido";

        Latitud = Coordenada("latitud", latitud, "Ingrese la latitud", "La latitud debe ser un número",
            90, "La latitud debe estar entre -90 y 90", "La latitud admite como máximo 7 decimales");
        Longitud = Coordenada("longitud", longitud, "Ingrese la longitud", "La longitud debe ser un número",
            180, "La longitud debe estar entre -180 y 180", "La longitud admite como máximo 7 decimales");
        // 0, 0 is the typical value of coordinates never loaded
        if (Latitud == 0 && Longitud == 0)
            _errores["latitud"] = CoordenadasCero;

        Opcional("horario", horario, 150, "El horario debe tener como máximo 150 caracteres");
        Opcional("servicios", servicios, 500, "Los servicios deben tener como máximo 500 caracteres");
    }

    public bool Valido => _errores.Count == 0;

    public IReadOnlyDictionary<string, string> Errores => _errores;

    /// <summary>Trimmed values as typed, kept in the form when it is shown again.</summary>
    public IReadOnlyDictionary<string, string> Valores => _valores;

    /// <summary>Code in upper case, e.g. AGE006.</summary>
    public string Codigo => _valores["codigo"].ToUpperInvariant();
    public string Nombre => _valores["nombre"];
    public string Direccion => _valores["direccion"];
    public string Ciudad => _valores["ciudad"];
    public string Provincia => _valores["provincia"];
    public string Telefono => _valores["telefono"];
    public string Correo => _valores["correo"];
    public string Horario => _valores["horario"];
    public string Servicios => _valores["servicios"];

    /// <summary>Parsed latitude, or null when it is missing or not a number.</summary>
    public decimal? Latitud { get; }

    /// <summary>Parsed longitude, or null when it is missing or not a number.</summary>
    public decimal? Longitud { get; }

    // Parses a coordinate and checks its range and decimals; null when it is not a number
    private decimal? Coordenada(string campo, string? valor, string vacio, string noNumero,
        decimal maximo, string fueraDeRango, string decimales)
    {
        string limpio = Limpiar(campo, valor);
        if (limpio.Length == 0)
        {
            _errores[campo] = vacio;
            return null;
        }
        if (!PatronNumero().IsMatch(limpio))
        {
            _errores[campo] = noNumero;
            return null;
        }
        string texto = limpio.Replace(',', '.');
        // A number too big for decimal is certainly out of range
        if (!decimal.TryParse(texto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal numero) || Math.Abs(numero) > maximo)
        {
            _errores[campo] = fueraDeRango;
            return null;
        }
        // Trailing zeros do not count (-0.2201640 has 6 decimals)
        int punto = texto.IndexOf('.');
        if (punto >= 0 && texto[(punto + 1)..].TrimEnd('0').Length > MaximoDecimales)
            _errores[campo] = decimales;
        return numero;
    }

    // Stores the trimmed value; returns true when it is present and within the limit
    private bool Requerido(string campo, string? valor, string vacio, int maximo, string largo)
    {
        string limpio = Limpiar(campo, valor);
        if (limpio.Length == 0)
        {
            _errores[campo] = vacio;
            return false;
        }
        return DentroDelLimite(campo, limpio, maximo, largo);
    }

    private bool Opcional(string campo, string? valor, int maximo, string largo)
        => DentroDelLimite(campo, Limpiar(campo, valor), maximo, largo);

    private string Limpiar(string campo, string? valor)
    {
        string limpio = valor?.Trim() ?? "";
        _valores[campo] = limpio;
        return limpio;
    }

    private bool DentroDelLimite(string campo, string limpio, int maximo, string largo)
    {
        if (limpio.Length <= maximo)
            return true;
        _errores[campo] = largo;
        return false;
    }

    [GeneratedRegex(@"^AGE[0-9]{3}$")]
    private static partial Regex PatronCodigo();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex PatronCorreo();

    // Plain decimal number: no exponent, no thousands separator
    [GeneratedRegex(@"^-?[0-9]+([.,][0-9]+)?$")]
    private static partial Regex PatronNumero();
}
