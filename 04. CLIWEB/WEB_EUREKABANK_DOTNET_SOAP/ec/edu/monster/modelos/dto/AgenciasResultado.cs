namespace ec.edu.monster.modelos.dto;

/// <summary>
/// An agency with its location. Latitud and Longitud are null when the server sent no valid
/// coordinate: such an agency is listed but not drawn on the map.
/// </summary>
public record AgenciaConsultada(int Id, string Nombre, string Direccion, double? Latitud, double? Longitud);

/// <summary>Answer of "Agencias": the agencies from the server, or the server's message.</summary>
public record AgenciasResultado(bool Ok, string Mensaje, IReadOnlyList<AgenciaConsultada> Agencias, bool SesionExpirada = false)
{
    public static AgenciasResultado Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, [], sesionExpirada);
}
