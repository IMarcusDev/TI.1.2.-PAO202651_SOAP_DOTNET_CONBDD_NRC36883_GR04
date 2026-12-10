using System.Text.RegularExpressions;

namespace ec.edu.monster.modelos.dto;

/// <summary>
/// Data of a new client (RF02). The web checks the same rules as the server, so the user sees
/// the problem before a call. The server still validates everything: this is not the only check.
/// </summary>
public record NuevoClienteForm(string Cuenta, string Usuario, string Clave, string Nombre, string Apellido, string Direccion, string Dni)
{
    public const int ClaveMinima = 6;
    public const string MensajeUsuario = "El usuario debe tener entre 3 y 50 letras, números o _";

    private static readonly Regex SoloDigitos30 = new(@"^\d{1,30}$");
    private static readonly Regex SoloDigitos20 = new(@"^\d{1,20}$");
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
        if (string.IsNullOrWhiteSpace(Nombre))
            errores["nombre"] = "El nombre es obligatorio";
        if (string.IsNullOrWhiteSpace(Apellido))
            errores["apellido"] = "El apellido es obligatorio";
        if (string.IsNullOrWhiteSpace(Direccion))
            errores["direccion"] = "La dirección es obligatoria";
        if (!SoloDigitos20.IsMatch(Dni))
            errores["dni"] = "El DNI es obligatorio y solo tiene números";
        return errores;
    }
}
