namespace ec.edu.monster.modelos.dto;

/// <summary>A client as the server lists it. Never carries a password.</summary>
public record ClienteConsultado(string Cuenta, string Usuario, string Nombre, string Apellido, string Direccion, string Dni, string Estado)
{
    public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
}

/// <summary>Answer of "Clientes": the list from the server, or its message.</summary>
public record ClientesResultado(bool Ok, string Mensaje, IReadOnlyList<ClienteConsultado> Clientes, bool SesionExpirada = false)
{
    public static ClientesResultado Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, [], sesionExpirada);
}

/// <summary>Answer of "registrarCliente": the new account number when it worked.</summary>
public record RegistroClienteResultado(bool Ok, string Mensaje, string NumeroCuenta, bool SesionExpirada = false)
{
    public static RegistroClienteResultado Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, "", sesionExpirada);
}
