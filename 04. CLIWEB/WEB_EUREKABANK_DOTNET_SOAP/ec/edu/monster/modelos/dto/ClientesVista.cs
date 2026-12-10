namespace ec.edu.monster.modelos.dto;

/// <summary>Model of the "Clientes" list view.</summary>
public class ClientesVista
{
    public bool SoloEmpleados { get; init; }
    public string? Mensaje { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<ClienteConsultado> Clientes { get; init; } = [];
}

/// <summary>Model of the "Registrar cliente" form. The password is never kept for the view.</summary>
public class ClienteNuevoVista
{
    public NuevoClienteForm Form { get; init; } = NuevoClienteForm.Vacio;
    public IReadOnlyDictionary<string, string> Errores { get; init; } = new Dictionary<string, string>();
    public string? Error { get; init; }
}
