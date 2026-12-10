using System.Text.RegularExpressions;

namespace ec.edu.monster.modelos.dto;

/// <summary>
/// Data of a new client (RF02). The web checks the same rules as the server, so the user sees
/// the problem before a call. The server still validates everything: this is not the only check.
/// </summary>
public record NuevoClienteForm(string Cuenta, string Usuario, string Clave, string Nombre, string Apellido, string Direccion, string Dni)
{
    public const int ClaveMinima = 6;
    public const int ClaveMaxima = 100;
    public const int NombreMaximo = 100;
    public const int DireccionMaxima = 200;
    public const string MensajeUsuario = "El usuario debe tener entre 3 y 50 letras, números o _";

    // [0-9], not \d: .NET's \d also accepts non-ASCII digits, which varchar stores as '?'
    private static readonly Regex SoloDigitos30 = new(@"^[0-9]{1,30}$");
    private static readonly Regex SoloDigitos20 = new(@"^[0-9]{1,20}$");
    private static readonly Regex SoloUsuario = new(@"^[A-Za-z0-9_]{3,50}$");

    public static NuevoClienteForm Vacio => new("", "", "", "", "", "", "");

    /// <summary>Errors by field name. Empty when the data can be sent.</summary>
    public Dictionary<string, string> Validar()
    {
        var errores = new Dictionary<string, string>();
        if (!SoloDigitos30.IsMatch(Cuenta))
            errores["cuenta"] = "La cuenta es obligatoria y solo tiene números";
        if (!SoloUsuario.IsMatch(Usuario))
            errores["usuario"] = MensajeUsuario;
        if (Clave.Length < ClaveMinima)
            errores["clave"] = $"La clave debe tener al menos {ClaveMinima} caracteres";
        else if (Clave.Length > ClaveMaxima)
            errores["clave"] = $"La clave puede tener hasta {ClaveMaxima} caracteres";
        if (string.IsNullOrWhiteSpace(Nombre))
            errores["nombre"] = "El nombre es obligatorio";
        else if (Nombre.Trim().Length > NombreMaximo)
            errores["nombre"] = $"El nombre puede tener hasta {NombreMaximo} caracteres";
        if (string.IsNullOrWhiteSpace(Apellido))
            errores["apellido"] = "El apellido es obligatorio";
        else if (Apellido.Trim().Length > NombreMaximo)
            errores["apellido"] = $"El apellido puede tener hasta {NombreMaximo} caracteres";
        if (string.IsNullOrWhiteSpace(Direccion))
            errores["direccion"] = "La dirección es obligatoria";
        else if (Direccion.Trim().Length > DireccionMaxima)
            errores["direccion"] = $"La dirección puede tener hasta {DireccionMaxima} caracteres";
        if (!SoloDigitos20.IsMatch(Dni))
            errores["dni"] = "El DNI es obligatorio y solo tiene números";
        return errores;
    }
}
