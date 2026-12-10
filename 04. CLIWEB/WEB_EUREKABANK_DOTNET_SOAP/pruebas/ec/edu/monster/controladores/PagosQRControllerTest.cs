using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

/// <summary>
/// Pagos QR (Parte Práctica Dos). Reglas de la pantalla: el empleado crea el cobro y muestra el QR;
/// el cliente pega o escanea el enlace, confirma con la clave de su cuenta y ve el comprobante.
/// La clave nunca vuelve a la página y el servidor solo se llama cuando la entrada es válida.
/// </summary>
public class PagosQRControllerTest : IDisposable
{
    private const string Token = "Token_de_prueba-QR-0123456789ABCD";
    private const string Clave = "clave-secreta-xyz";
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task AnEmpleadoCreatesACobroAndSeesItsQr()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarEstablecimientos", EstablecimientosOk());
        _app.Transporte.Responder("crearSolicitudQR", SolicitudOk("25.50"));
        _app.Transporte.Responder("consultarSolicitudQR", SolicitudOk("25.50"));

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync("/pagosqr", "/pagosqr/crear",
            ("idEstablecimiento", "1"), ("importe", "25.50"));
        string pagina = await navegador.HtmlAsync("/pagosqr/cobro/" + Token);

        Assert.Equal("/pagosqr/cobro/" + Token, respuesta.Headers.Location?.OriginalString);
        Assert.Equal("25.50", _app.Transporte.Ultima("crearSolicitudQR").Parametro("importe"));
        Assert.Equal("1", _app.Transporte.Ultima("crearSolicitudQR").Parametro("idEstablecimiento"));
        // Razor codifica el '+' de "svg+xml" como &#x2B;; el navegador lo decodifica igual
        Assert.Contains("data:image/svg&#x2B;xml;base64,", pagina);
        Assert.Contains("/PagosQR/Resolver/" + Token, pagina);
        Assert.Contains("Cafeteria Nandu", pagina);
    }

    [Fact]
    public async Task AClienteCannotCreateACobro()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        _app.Transporte.Responder("consultarPagosQR", PagosOk());
        string pagina = await navegador.PostHtmlDesdeAsync("/pagosqr", "/pagosqr/crear", ("idEstablecimiento", "1"), ("importe", "25.50"));

        Assert.Contains("Esta pantalla es solo para empleados", pagina);
        Assert.Equal(0, _app.Transporte.Llamadas("crearSolicitudQR"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("10.555")]
    [InlineData("abc")]
    public async Task AnInvalidAmountIsRejectedWithoutCallingTheServer(string importe)
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarEstablecimientos", EstablecimientosOk());

        string pagina = await navegador.PostHtmlDesdeAsync("/pagosqr", "/pagosqr/crear", ("idEstablecimiento", "1"), ("importe", importe));

        Assert.Contains("El importe debe ser mayor que cero", pagina);
        Assert.Equal(0, _app.Transporte.Llamadas("crearSolicitudQR"));
    }

    [Fact]
    public async Task TheClienteSeesTheMerchantAndPaysFromTheOwnAccount()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarSolicitudQR", SolicitudOk("25.50"));

        string pagina = await navegador.HtmlAsync("/pagosqr/resolver/" + Token);

        Assert.Contains("Cafeteria Nandu", pagina);
        Assert.Contains("name=\"clave\"", pagina);
        Assert.Contains("00100001", pagina);
    }

    [Fact]
    public async Task PaymentGoesToTheServerWithTheAccountAndAReceiptIsShownWithoutTheKey()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarSolicitudQR", SolicitudOk("25.50"));
        _app.Transporte.Responder("pagarSolicitudQR", PagoOk("25.50", "474.50"));

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync("/pagosqr/resolver/" + Token, "/pagosqr/pagar", ("token", Token), ("clave", Clave));
        string comprobante = await navegador.HtmlAsync("/pagosqr/comprobante");

        var peticion = _app.Transporte.Ultima("pagarSolicitudQR");
        Assert.Equal("00100001", peticion.Parametro("cuentaOrigen"));
        Assert.Equal(Clave, peticion.Parametro("clave"));
        Assert.Equal("/pagosqr/comprobante", respuesta.Headers.Location?.OriginalString);
        Assert.Contains("Número de comprobante", comprobante);
        Assert.Contains("474.50", comprobante);
        Assert.Contains("0e1f2a3b-0000-0000-0000-000000000000", comprobante);
        Assert.DoesNotContain(Clave, comprobante);
    }

    [Fact]
    public async Task AWrongKeyShowsTheServerMessageAndNeverEchoesTheKey()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarSolicitudQR", SolicitudOk("25.50"));
        _app.Transporte.Responder("pagarSolicitudQR", SoapRespuestas.Error("pagarSolicitudQR", "Clave de cuenta incorrecta"));

        string pagina = await navegador.PostHtmlDesdeAsync("/pagosqr/resolver/" + Token, "/pagosqr/pagar", ("token", Token), ("clave", Clave));

        Assert.Contains("Clave de cuenta incorrecta", pagina);
        Assert.Contains("Cafeteria Nandu", pagina);
        Assert.DoesNotContain(Clave, pagina);
    }

    [Fact]
    public async Task APaidRequestOffersNoPaymentForm()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarSolicitudQR", SolicitudOk("25.50", estado: "CONFIRMADO", vigente: false));

        string pagina = await navegador.HtmlAsync("/pagosqr/resolver/" + Token);

        Assert.DoesNotContain("name=\"clave\"", pagina);
        Assert.Contains("Ya fue procesada o cancelada", pagina);
    }

    [Fact]
    public async Task AnEmpleadoCannotPayAQr()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string pagina = await navegador.HtmlAsync("/pagosqr/resolver/" + Token);

        Assert.Contains("Solo un cliente puede pagar un código QR", pagina);
        Assert.Equal(0, _app.Transporte.Llamadas("pagarSolicitudQR"));
    }

    [Fact]
    public async Task AnEmpleadoSeesTheHistoryOfAnyAccountByNumber()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarEstablecimientos", EstablecimientosOk());
        _app.Transporte.Responder("consultarPagosQR", PagosOk());

        string pagina = await navegador.HtmlAsync("/pagosqr?cuenta=00100002");

        Assert.Equal("00100002", _app.Transporte.Ultima("consultarPagosQR").Parametro("cuenta"));
        Assert.Contains("Cafeteria Nandu", pagina);
        Assert.Contains("CONFIRMADO", pagina);
    }

    [Fact]
    public async Task TheClienteSeesTheHistoryOfHisAccount()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarPagosQR", PagosOk());

        string pagina = await navegador.HtmlAsync("/pagosqr");

        Assert.Equal("00100001", _app.Transporte.Ultima("consultarPagosQR").Parametro("cuenta"));
        Assert.Contains("Cafeteria Nandu", pagina);
        Assert.Contains("CONFIRMADO", pagina);
    }

    [Fact]
    public async Task AnExpiredTokenEndsTheSession()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarPagosQR", SoapRespuestas.Error("consultarPagosQR", "Token inválido o sesión expirada"));

        HttpResponseMessage respuesta = await navegador.GetAsync("/pagosqr");
        HttpResponseMessage menu = await navegador.GetAsync("/menu");

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
        Assert.Equal("/login", menu.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("https://eurekabank.example/PagosQR/Resolver/Token_de_prueba-QR-0123456789ABCD", "Token_de_prueba-QR-0123456789ABCD")]
    [InlineData("Token_de_prueba-QR-0123456789ABCD", "Token_de_prueba-QR-0123456789ABCD")]
    [InlineData("  https://x.example/PagosQR/Resolver/Token_de_prueba-QR-0123456789ABCD?origen=1  ", "Token_de_prueba-QR-0123456789ABCD")]
    [InlineData("https://x.example/PagosQR/Resolver/corto", null)]
    [InlineData("hola mundo", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void TheTokenIsReadFromAPastedLinkOrACode(string? entrada, string? esperado)
    {
        Assert.Equal(esperado, PagosQRController.ExtraerToken(entrada));
    }

    private static string EstablecimientosOk() => SoapRespuestas.Sobre("consultarEstablecimientos",
        "<Estado>OK</Estado><Mensaje>Consulta de establecimientos exitosa</Mensaje>"
        + "<Establecimientos>"
        + "<EstablecimientoDTO><Id>1</Id><Nombre>Cafeteria Nandu</Nombre><Activo>true</Activo></EstablecimientoDTO>"
        + "<EstablecimientoDTO><Id>2</Id><Nombre>Tienda Cerrada Demo</Nombre><Activo>false</Activo></EstablecimientoDTO>"
        + "</Establecimientos>");

    private static string SolicitudOk(string importe, string estado = "PENDIENTE", bool vigente = true)
        => SoapRespuestas.Sobre("crearSolicitudQR",
            "<Estado>OK</Estado><Mensaje>Solicitud QR creada</Mensaje>"
            + $"<Token>{Token}</Token><IdEstablecimiento>1</IdEstablecimiento><Comercio>Cafeteria Nandu</Comercio>"
            + $"<Importe>{importe}</Importe><FechaExpiracion>2026-12-10T10:10:00</FechaExpiracion>"
            + $"<EstadoSolicitud>{estado}</EstadoSolicitud><Vigente>{(vigente ? "true" : "false")}</Vigente>");

    private static string PagoOk(string importe, string saldo)
        => SoapRespuestas.Sobre("pagarSolicitudQR",
            "<Estado>OK</Estado><Mensaje>Pago QR registrado correctamente</Mensaje><IdPago>1001</IdPago>"
            + "<Referencia>0e1f2a3b-0000-0000-0000-000000000000</Referencia><Comercio>Cafeteria Nandu</Comercio>"
            + $"<Importe>{importe}</Importe><CuentaOrigen>00100001</CuentaOrigen>"
            + "<FechaPago>2026-12-10T10:02:00</FechaPago>"
            + $"<NuevoSaldo>{saldo}</NuevoSaldo>");

    private static string PagosOk() => SoapRespuestas.Sobre("consultarPagosQR",
        "<Estado>OK</Estado><Mensaje>Consulta de pagos QR exitosa</Mensaje>"
        + "<Pagos><PagoQRDTO><IdPago>1001</IdPago><Referencia>0e1f2a3b-0000-0000-0000-000000000000</Referencia>"
        + "<Comercio>Cafeteria Nandu</Comercio><CuentaOrigen>00100001</CuentaOrigen><Importe>25.50</Importe>"
        + "<FechaPago>2026-12-10T10:02:00</FechaPago><Estado>CONFIRMADO</Estado></PagoQRDTO></Pagos>");
}
