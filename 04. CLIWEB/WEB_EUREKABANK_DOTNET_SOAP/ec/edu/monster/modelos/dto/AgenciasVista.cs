using System.Text.Encodings.Web;
using System.Text.Json;

namespace ec.edu.monster.modelos.dto;

/// <summary>Model of the "Agencias" view.</summary>
public class AgenciasVista
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        // Keep "ñ" as is; Razor still escapes the attribute value
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string? Error { get; init; }
    public IReadOnlyList<AgenciaConsultada> Agencias { get; init; } = [];

    /// <summary>The agencies as JSON for the map script (camelCase, read by agencias.js).</summary>
    public string Json => JsonSerializer.Serialize(
        Agencias.Select(a => new { a.Id, a.Nombre, a.Direccion, a.Latitud, a.Longitud }), Opciones);
}
