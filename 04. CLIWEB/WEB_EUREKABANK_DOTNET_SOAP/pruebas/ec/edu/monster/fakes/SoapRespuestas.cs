using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace ec.edu.monster.fakes;

/// <summary>
/// Response envelopes shaped like the ones SoapCore (XmlSerializer) returns for
/// WS_EUREKABANK_DOTNET_SOAP: namespace http://tempuri.org/, PascalCase fields, &lt;op&gt;Result wrapper.
/// </summary>
public static class SoapRespuestas
{
    public static string Sobre(string operacion, string campos)
        => "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\"><s:Body>"
         + $"<{operacion}Response xmlns=\"http://tempuri.org/\"><{operacion}Result>{campos}</{operacion}Result></{operacion}Response>"
         + "</s:Body></s:Envelope>";

    public static string LoginOk(string operacion, string nombre, string tipoUsuario, string token = "token-123")
        => Sobre(operacion,
            "<Estado>OK</Estado><Mensaje>Ingreso de sesión exitoso</Mensaje>"
            + $"<Token>{token}</Token><Nombre>{nombre}</Nombre><EstadoUsuario>ACTIVO</EstadoUsuario>"
            + $"<TipoUsuario>{tipoUsuario}</TipoUsuario><Perfil>{tipoUsuario.ToUpperInvariant()}</Perfil>");

    public static string Error(string operacion, string mensaje)
        => Sobre(operacion, $"<Estado>ERROR</Estado><Mensaje>{mensaje}</Mensaje>");

    public static string MovimientoOk(string operacion, string mensaje, int numero, string nuevoSaldo)
        => Sobre(operacion,
            $"<Estado>OK</Estado><Mensaje>{mensaje}</Mensaje><IdMovimiento>{numero}</IdMovimiento>"
            + $"<NumeroMovimiento>{numero}</NumeroMovimiento><NuevoSaldo>{nuevoSaldo}</NuevoSaldo>");

    public static string ConsultaOk(params (int Numero, string Fecha, string Tipo, string Accion, string Importe, string Referencia)[] movimientos)
        => Sobre("consultarMovimientos",
            "<Estado>OK</Estado><Mensaje>Consulta de movimientos exitosa</Mensaje>"
            + "<Cuenta><NumeroCuenta>00100001</NumeroCuenta><Titular>Ana Pérez</Titular><Moneda>USD</Moneda>"
            + "<Saldo>379.50</Saldo><EstadoCuenta>ACTIVO</EstadoCuenta></Cuenta>"
            + "<Movimientos>"
            + string.Concat(movimientos.Select(m =>
                $"<MovimientoDTO><NumeroMovimiento>{m.Numero}</NumeroMovimiento><Fecha>{m.Fecha}</Fecha>"
                + $"<TipoMovimiento>{m.Tipo}</TipoMovimiento><Accion>{m.Accion}</Accion><Importe>{m.Importe}</Importe>"
                + $"<CuentaReferencia>{m.Referencia}</CuentaReferencia></MovimientoDTO>"))
            + "</Movimientos>");

    public static string Falla(string mensaje)
        => "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\"><s:Body><s:Fault>"
         + $"<faultcode>s:Client</faultcode><faultstring>{mensaje}</faultstring></s:Fault></s:Body></s:Envelope>";

    // ---------- revisado y aprobado por Marcos Escobar: mashup ----------
    // The reader ignores the name of the operation element, so these helpers use a generic one.
    // The fields are built as a JSON tree (same shape as the REST fixtures) and written as XML the
    // way XmlSerializer does: PascalCase names, nulls omitted, text escaped, invariant numbers.

    public const string Operacion = "respuesta";

    public static string Error(string mensaje) => Error(Operacion, Seguro(mensaje));

    public static string Exito(string mensaje = "Operación exitosa")
        => Sobre(Operacion, $"<Estado>OK</Estado><Mensaje>{Seguro(mensaje)}</Mensaje>");

    public static string MovimientoOk(string mensaje, int numero, string nuevoSaldo)
        => MovimientoOk(Operacion, mensaje, numero, nuevoSaldo);

    /// <summary>Envelope of an OK answer whose fields are the given JSON object.</summary>
    public static string Desde(JsonObject campos)
    {
        var resultado = new XElement("r", new XElement("Estado", "OK"));
        foreach (KeyValuePair<string, JsonNode?> campo in campos)
            Agregar(resultado, campo.Key, campo.Value);
        return Sobre(Operacion, string.Concat(resultado.Elements().Select(e => e.ToString(SaveOptions.DisableFormatting))));
    }

    /// <summary>listarMonedas with EUR, GBP and JPY.</summary>
    public static string Monedas()
        => Desde(new JsonObject
        {
            ["mensaje"] = "Consulta de monedas exitosa",
            ["monedas"] = new JsonArray(
                new JsonObject { ["codigo"] = "EUR", ["nombre"] = "Euro" },
                new JsonObject { ["codigo"] = "GBP", ["nombre"] = "Libra esterlina" },
                new JsonObject { ["codigo"] = "JPY", ["nombre"] = "Yen japonés" }),
        });

    /// <summary>convertirMonto of 20.00 USD to EUR at 0.92404 with 480.00 left.</summary>
    public static string ConversionOk(string importe = "20.00", string moneda = "EUR", string tasa = "0.92404",
        string convertido = "18.48", string saldoRestante = "480.00")
        => Desde(new JsonObject
        {
            ["mensaje"] = "Conversión realizada correctamente",
            ["importe"] = importe,
            ["monedaOrigen"] = "USD",
            ["monedaDestino"] = moneda,
            ["tasa"] = tasa,
            ["importeConvertido"] = convertido,
            ["fechaTasa"] = "2026-12-12",
            ["saldoRestante"] = saldoRestante,
            ["proveedor"] = "Frankfurter",
        });

    // ---------- revisado y aprobado por Marcos Escobar: multicurrency accounts (Fase 6) ----------

    /// <summary>
    /// cotizarTransferencia; by default between two USD accounts (no conversion). With conversion,
    /// e.g. Cotizacion(true, "20.00", "USD", "EUR", "0.8625", "17.25").
    /// </summary>
    public static string Cotizacion(bool conversion = false, string importe = "20.00", string origen = "USD",
        string destino = "USD", string? tasa = null, string? convertido = null)
    {
        var campos = new JsonObject
        {
            ["mensaje"] = "Cotización realizada correctamente",
            ["conversion"] = conversion,
            ["importe"] = importe,
            ["monedaOrigen"] = origen,
            ["monedaDestino"] = destino,
            ["importeConvertido"] = convertido ?? importe,
        };
        if (conversion)
        {
            campos["tasa"] = tasa ?? "1";
            campos["fechaTasa"] = "2026-12-11";
            campos["proveedor"] = "Frankfurter";
        }
        return Desde(campos);
    }

    /// <summary>registrarTransferencia between a USD and an EUR account: the movement plus the conversion data.</summary>
    public static string TransferenciaConversionOk(int numero, string nuevoSaldo)
        => Desde(new JsonObject
        {
            ["mensaje"] = "Transferencia registrada correctamente",
            ["idMovimiento"] = numero,
            ["numeroMovimiento"] = numero,
            ["nuevoSaldo"] = nuevoSaldo,
            ["conversion"] = true,
            ["monedaOrigen"] = "USD",
            ["monedaDestino"] = "EUR",
            ["tasa"] = "0.8630",
            ["importeConvertido"] = "17.26",
            ["fechaTasa"] = "2026-12-12",
        });

    /// <summary>consultarMovimientos of an account in another currency; movimientos is raw MovimientoDTO XML.</summary>
    public static string ConsultaDe(string cuenta, string moneda, string saldo, string movimientos = "")
        => Sobre("consultarMovimientos",
            "<Estado>OK</Estado><Mensaje>Consulta de movimientos exitosa</Mensaje>"
            + $"<Cuenta><NumeroCuenta>{cuenta}</NumeroCuenta><Titular>Ana Pérez</Titular><Moneda>{moneda}</Moneda>"
            + $"<Saldo>{saldo}</Saldo><EstadoCuenta>ACTIVO</EstadoCuenta></Cuenta>"
            + $"<Movimientos>{movimientos}</Movimientos>");

    private static void Agregar(XElement padre, string nombre, JsonNode? valor)
    {
        if (valor is null)
            return;
        var elemento = new XElement(char.ToUpperInvariant(nombre[0]) + nombre[1..]);
        switch (valor)
        {
            case JsonObject objeto:
                foreach (KeyValuePair<string, JsonNode?> campo in objeto)
                    Agregar(elemento, campo.Key, campo.Value);
                break;
            case JsonArray lista:
                foreach (JsonNode? item in lista)
                    Agregar(elemento, "item", item);
                break;
            default:
                elemento.Value = valor.GetValueKind() == JsonValueKind.String
                    ? valor.GetValue<string>()
                    : valor.ToJsonString();
                break;
        }
        padre.Add(elemento);
    }

    private static string Seguro(string texto) => new XText(texto).ToString();
}
