using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>Establecimientos (ECUD12), Historial de pagos and the reversal of a payment (ECUD14/15).</summary>
public class EstablecimientosHistorialTest : IDisposable
{
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    // ---------- Establecimientos ----------

    [Fact]
    public async Task TheEmpleadoSeesEachMerchantWithItsQrImage()
    {
        _app.Transporte.Responder("listarEstablecimientos", SoapPagosQr.Establecimientos(SoapPagosQr.Establecimiento("Monstruos <SA>")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/establecimientos");

        Assert.Contains("src=\"/qr.png?contenido=EUREKABANK%7CPAY%7C3f2504e0-4f89-11d3-9a0c-0305e82c3301\"", html);
        Assert.Contains("download=\"qr-1799999999001.png\"", html);
        Assert.Contains("Monstruos &lt;SA&gt;", html);
        Assert.Contains("<span class=\"estado estado--ok\">ACTIVO</span>", html);
        Assert.Contains("<dd>12/12/2026 09:00 · monster</dd>", html);
        Assert.Contains("nav__item nav__item--active\" href=\"/establecimientos\"", html);
    }

    [Fact]
    public async Task NoMerchantsShowsMike()
    {
        _app.Transporte.Responder("listarEstablecimientos", SoapPagosQr.Establecimientos());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/establecimientos");

        Assert.Contains("Aún no hay establecimientos registrados", html);
    }

    [Fact]
    public async Task InvalidMerchantDataIsShownWithoutCallingTheServer()
    {
        _app.Transporte.Responder("listarEstablecimientos", SoapPagosQr.Establecimientos());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/establecimientos",
            ("nombre", ""), ("ruc", "17999"), ("direccion", "Av. 2"), ("correo", "x@"), ("cuentaReceptora", ""));

        Assert.Contains("Ingrese el nombre del establecimiento", html);
        Assert.Contains("El RUC debe tener 13 dígitos", html);
        Assert.Contains("El correo electrónico no es válido", html);
        Assert.Contains("id=\"cuenta-error\"", html);
        Assert.Contains("Ingrese la cuenta receptora", html);
        Assert.Contains("value=\"Av. 2\"", html);
        Assert.Equal(0, _app.Transporte.Llamadas("registrarEstablecimiento"));
    }

    [Fact]
    public async Task AValidMerchantIsRegisteredAndTheMessageIsShownOnce()
    {
        _app.Transporte.Responder("listarEstablecimientos", SoapPagosQr.Establecimientos());
        _app.Transporte.Responder("registrarEstablecimiento", SoapPagosQr.Registro(SoapPagosQr.Establecimiento("Monstruos SA")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.PostAsync("/establecimientos",
            ("nombre", " Monstruos SA "), ("ruc", "1799999999001"), ("direccion", "Av. 2"), ("telefono", ""),
            ("correo", ""), ("cuentaReceptora", "00100004"));

        Assert.Equal("/establecimientos", respuesta.Headers.Location?.OriginalString);
        PeticionSoap peticion = _app.Transporte.Ultima("registrarEstablecimiento");
        Assert.Equal("Monstruos SA", peticion.Parametro("nombre"));
        Assert.Equal("00100004", peticion.Parametro("cuentaReceptora"));
        Assert.Null(peticion.Parametro("telefono"));
        Assert.Contains("<p class=\"alert alert--success\" role=\"status\">Establecimiento registrado correctamente</p>",
            await navegador.HtmlAsync("/establecimientos"));
        Assert.DoesNotContain("Establecimiento registrado correctamente", await navegador.HtmlAsync("/establecimientos"));
    }

    [Fact]
    public async Task AServerRegistrationErrorKeepsTheValues()
    {
        _app.Transporte.Responder("listarEstablecimientos", SoapPagosQr.Establecimientos());
        _app.Transporte.Responder("registrarEstablecimiento", SoapRespuestas.Error("La cuenta receptora no existe"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/establecimientos",
            ("nombre", "Monstruos SA"), ("ruc", "1799999999001"), ("direccion", "Av. 2"), ("cuentaReceptora", "99999999"));

        Assert.Contains("La cuenta receptora no existe", html);
        Assert.Contains("value=\"99999999\"", html);
    }

    // ---------- Historial de pagos ----------

    [Fact]
    public async Task AClienteSeesOnlyTheirOwnPaymentsNewestFirstWithoutReversal()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial(
            SoapPagosQr.Pago("PQR-1", 10), SoapPagosQr.Pago("PQR-3", 30), SoapPagosQr.Pago("PQR-2", 20, estado: "ANULADO")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/historial-pagos?cuenta=00100002");

        Assert.Equal("00100001", _app.Transporte.Ultima("historialPagos").Parametro("cuenta"));
        Assert.True(html.IndexOf("PQR-3", StringComparison.Ordinal) < html.IndexOf("PQR-2", StringComparison.Ordinal));
        Assert.True(html.IndexOf("PQR-2", StringComparison.Ordinal) < html.IndexOf("PQR-1", StringComparison.Ordinal));
        Assert.Contains("href=\"/comprobante?referencia=PQR-3\"", html);
        Assert.DoesNotContain("action=\"/anular-pago\"", html);
        Assert.DoesNotContain("Número de cuenta", html);
    }

    [Fact]
    public async Task TheEmpleadoCanReversePagadoPaymentsOnly()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial(
            SoapPagosQr.Pago("PQR-1", 10), SoapPagosQr.Pago("PQR-2", 20, estado: "ANULADO")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/historial-pagos?cuenta=%2000100001%20");

        Assert.Equal("00100001", _app.Transporte.Ultima("historialPagos").Parametro("cuenta"));
        Assert.Contains("Pagos de la cuenta 00100001", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "action=\"/anular-pago\""));
        Assert.Contains("Por monster · 12/12/2026 12:00", html);
    }

    [Fact]
    public async Task NoPaymentsShowsMike()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/historial-pagos");

        Assert.Contains("No hay pagos registrados", html);
        Assert.Contains("monstruo_mike.png", html);
    }

    // ---------- Reversal ----------

    [Fact]
    public async Task ReversingSendsTheReasonAndReturnsToTheSameAccount()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial(SoapPagosQr.Pago("PQR-1", 10)));
        _app.Transporte.Responder("anularPago", SoapPagosQr.ResultadoPago("Pago anulado correctamente", SoapPagosQr.Pago("PQR-1", 10, estado: "ANULADO")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync("/historial-pagos?cuenta=00100001", "/anular-pago",
            ("referencia", "PQR-1"), ("motivo", " Cobro duplicado "), ("cuenta", "00100001"));

        Assert.Equal("/historial-pagos?cuenta=00100001", respuesta.Headers.Location?.OriginalString);
        PeticionSoap peticion = _app.Transporte.Ultima("anularPago");
        Assert.Equal("PQR-1", peticion.Parametro("referencia"));
        Assert.Equal("Cobro duplicado", peticion.Parametro("motivo"));
        Assert.Contains("<p class=\"alert alert--success\" role=\"status\">Pago anulado correctamente (PQR-1)</p>",
            await navegador.HtmlAsync("/historial-pagos?cuenta=00100001"));
    }

    [Theory]
    [InlineData("", "Cobro duplicado", HistorialPagosController.ReferenciaVacia)]
    [InlineData("PQR-1", " ", HistorialPagosController.MotivoVacio)]
    public async Task AReversalNeedsAReferenceAndAReason(string referencia, string motivo, string mensaje)
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.PostDesdeAsync("/historial-pagos", "/anular-pago", ("referencia", referencia), ("motivo", motivo));

        Assert.Equal(0, _app.Transporte.Llamadas("anularPago"));
        Assert.Contains(mensaje, await navegador.HtmlAsync("/historial-pagos"));
    }

    [Fact]
    public async Task AReasonLongerThan200IsRejected()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.PostDesdeAsync("/historial-pagos", "/anular-pago", ("referencia", "PQR-1"), ("motivo", new string('m', 201)));

        Assert.Contains(HistorialPagosController.MotivoLargo, await navegador.HtmlAsync("/historial-pagos"));
        Assert.Equal(0, _app.Transporte.Llamadas("anularPago"));
    }

    [Fact]
    public async Task AClienteCannotReverse()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync("/historial-pagos", "/anular-pago",
            ("referencia", "PQR-1"), ("motivo", "x"));

        Assert.Equal("/menu", respuesta.Headers.Location?.OriginalString);
        Assert.Equal(0, _app.Transporte.Llamadas("anularPago"));
    }

    [Fact]
    public async Task AServerReversalErrorIsShown()
    {
        _app.Transporte.Responder("historialPagos", SoapPagosQr.Historial());
        _app.Transporte.Responder("anularPago", SoapRespuestas.Error("El pago ya fue anulado"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.PostDesdeAsync("/historial-pagos", "/anular-pago", ("referencia", "PQR-1"), ("motivo", "x"));

        Assert.Contains("role=\"alert\">El pago ya fue anulado (PQR-1)</p>", await navegador.HtmlAsync("/historial-pagos"));
    }
}
