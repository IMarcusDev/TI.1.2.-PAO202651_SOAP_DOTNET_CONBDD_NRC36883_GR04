using System.Text.Json.Nodes;

namespace ec.edu.monster.fakes;

// revisado y aprobado por Marcos Escobar
/// <summary>Agencia bodies shaped like WS_EUREKABANK_DOTNET_SOAP (written as XML by SoapRespuestas.Desde).</summary>
public static class SoapAgencias
{
    public static JsonObject Publica(string codigo, string nombre, string ciudad, decimal? latitud, decimal? longitud,
        string? telefono = "02-2500000")
        => new()
        {
            ["codigo"] = codigo,
            ["nombre"] = nombre,
            ["direccion"] = "Av. Amazonas N24",
            ["ciudad"] = ciudad,
            ["provincia"] = "Pichincha",
            ["telefono"] = telefono,
            ["correo"] = null,
            ["horario"] = "Lunes a viernes 08:30-17:00",
            ["servicios"] = null,
            ["latitud"] = latitud,
            ["longitud"] = longitud,
        };

    public static JsonObject Completa(string codigo, string nombre, string estado)
    {
        JsonObject a = Publica(codigo, nombre, "Quito", -0.2201640m, -78.5123270m);
        a["idAgencia"] = 1;
        a["estadoAgencia"] = estado;
        a["empleadoRegistro"] = "monster";
        a["fechaRegistro"] = "2026-12-12T10:30:00";
        return a;
    }

    public static string Lista(params JsonObject[] agencias)
        => SoapRespuestas.Desde(new JsonObject
        {
            ["mensaje"] = "Consulta de agencias exitosa",
            ["agencias"] = new JsonArray(agencias.Select(a => (JsonNode)a).ToArray()),
        });

    public static string Resultado(string mensaje, JsonObject agencia)
        => SoapRespuestas.Desde(new JsonObject { ["mensaje"] = mensaje, ["agencia"] = agencia });
}
