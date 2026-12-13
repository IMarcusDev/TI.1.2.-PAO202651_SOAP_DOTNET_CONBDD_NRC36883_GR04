using System.Text.RegularExpressions;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Validation of the merchant registration form (ECUD12), with the same limits as the server so the
/// user sees every problem at once. The server validates again. Errors and typed values are kept
/// per field name so the view can show them under each input.
/// </summary>
public sealed partial class EstablecimientoForm
{
    private readonly Dictionary<string, string> _errores = [];
    private readonly Dictionary<string, string> _valores = [];

    public EstablecimientoForm(string? nombre, string? ruc, string? direccion, string? telefono, string? correo,
        string? cuentaReceptora)
    {
        Requerido("nombre", nombre, "Ingrese el nombre del establecimiento", 120, "El nombre debe tener como máximo 120 caracteres");
        if (Requerido("ruc", ruc, "Ingrese el RUC", 13, "El RUC debe tener 13 dígitos") && !PatronRuc().IsMatch(_valores["ruc"]))
            _errores["ruc"] = "El RUC debe tener 13 dígitos";
        Requerido("direccion", direccion, "Ingrese la dirección", 200, "La dirección debe tener como máximo 200 caracteres");
        Opcional("telefono", telefono, 20, "El teléfono debe tener como máximo 20 caracteres");
        if (Opcional("correo", correo, 120, "El correo debe tener como máximo 120 caracteres")
            && _valores["correo"].Length > 0 && !PatronCorreo().IsMatch(_valores["correo"]))
            _errores["correo"] = "El correo electrónico no es válido";
        Requerido("cuentaReceptora", cuentaReceptora, "Ingrese la cuenta receptora", MovimientoForm.MaxCuenta,
            "La cuenta debe tener como máximo 30 caracteres");
    }

    public bool Valido => _errores.Count == 0;
    public IReadOnlyDictionary<string, string> Errores => _errores;

    /// <summary>Trimmed values, kept in the form when it is shown again.</summary>
    public IReadOnlyDictionary<string, string> Valores => _valores;

    public string Nombre => _valores["nombre"];
    public string Ruc => _valores["ruc"];
    public string Direccion => _valores["direccion"];
    public string Telefono => _valores["telefono"];
    public string Correo => _valores["correo"];
    public string CuentaReceptora => _valores["cuentaReceptora"];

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

    [GeneratedRegex(@"^[0-9]{13}$")]
    private static partial Regex PatronRuc();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex PatronCorreo();
}
