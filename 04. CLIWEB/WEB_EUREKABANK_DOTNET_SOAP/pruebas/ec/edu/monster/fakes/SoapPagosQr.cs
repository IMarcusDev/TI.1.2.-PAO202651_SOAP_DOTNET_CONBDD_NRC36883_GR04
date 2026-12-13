using System.Text.Json.Nodes;

namespace ec.edu.monster.fakes;

// revisado y aprobado por Marcos Escobar
/// <summary>PagoQr bodies shaped like WS_EUREKABANK_DOTNET_SOAP (written as XML by SoapRespuestas.Desde).</summary>
public static class SoapPagosQr
{
    public const string Qr = "EUREKABANK|PAY|3f2504e0-4f89-11d3-9a0c-0305e82c3301";

    public static string Comercio(string nombre = "Monstruos SA")
        => SoapRespuestas.Desde(new JsonObject
        {
            ["mensaje"] = "Consulta exitosa",
            ["comercio"] = new JsonObject
            {
                ["nombre"] = nombre,
                ["ruc"] = "1799999999001",
                ["direccion"] = "Av. Sulley 1",
                ["contenidoQr"] = Qr,
            },
        });

    public static JsonObject Pago(string referencia, int numero, string estado = "PAGADO", decimal? nuevoSaldo = null)
        => new()
        {
            ["referencia"] = referencia,
            ["fecha"] = "2026-12-12T11:05:00",
            ["comercio"] = "Monstruos SA",
            ["ruc"] = "1799999999001",
            ["cuentaOrigen"] = "00100001",
            ["importe"] = 3.15m,
            ["moneda"] = "USD",
            ["estadoPago"] = estado,
            ["numeroMovimiento"] = numero,
            ["nuevoSaldo"] = nuevoSaldo,
            ["anuladoPor"] = estado == "ANULADO" ? "monster" : null,
            ["motivoAnulacion"] = estado == "ANULADO" ? "Cobro duplicado" : null,
            ["fechaAnulacion"] = estado == "ANULADO" ? "2026-12-12T12:00:00" : null,
        };

    public static string ResultadoPago(string mensaje, JsonObject pago)
        => SoapRespuestas.Desde(new JsonObject { ["mensaje"] = mensaje, ["pago"] = pago });

    public static string Historial(params JsonObject[] pagos)
        => SoapRespuestas.Desde(new JsonObject
        {
            ["mensaje"] = "Consulta de pagos exitosa",
            ["pagos"] = new JsonArray(pagos.Select(p => (JsonNode)p).ToArray()),
        });

    public static JsonObject Establecimiento(string nombre, string estado = "ACTIVO")
        => new()
        {
            ["idEstablecimiento"] = 1,
            ["nombre"] = nombre,
            ["ruc"] = "1799999999001",
            ["direccion"] = "Av. Sulley 1",
            ["telefono"] = null,
            ["correo"] = null,
            ["cuentaReceptora"] = "00100004",
            ["estadoEstablecimiento"] = estado,
            ["empleadoRegistro"] = "monster",
            ["fechaRegistro"] = "2026-12-12T09:00:00",
            ["contenidoQr"] = Qr,
        };

    public static string Establecimientos(params JsonObject[] lista)
        => SoapRespuestas.Desde(new JsonObject
        {
            ["mensaje"] = "Consulta de establecimientos exitosa",
            ["establecimientos"] = new JsonArray(lista.Select(e => (JsonNode)e).ToArray()),
        });

    public static string Registro(JsonObject establecimiento)
        => SoapRespuestas.Desde(new JsonObject
        {
            ["mensaje"] = "Establecimiento registrado correctamente",
            ["establecimiento"] = establecimiento,
        });
}
