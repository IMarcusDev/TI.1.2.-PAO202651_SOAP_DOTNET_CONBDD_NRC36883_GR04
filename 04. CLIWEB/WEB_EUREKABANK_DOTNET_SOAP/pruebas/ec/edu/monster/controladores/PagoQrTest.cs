using System.Net;
using System.Text.RegularExpressions;
using ec.edu.monster.fakes;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Pagar con QR (ECUD13) with its receipt, the idempotency of a scan and the QR image of the
/// merchants (ECUD12).
/// </summary>
public partial class PagoQrTest : IDisposable
{
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    // ---------- Access ----------

    [Fact]
    public async Task AnEmpleadoCannotPayWithQr()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.GetAsync("/pago-qr");

        Assert.Equal("/menu", respuesta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task TheClienteSeesPagarConQrAndNotEstablecimientos()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string menu = await navegador.HtmlAsync("/menu");

        Assert.Contains("href=\"/pago-qr\"", menu);
        Assert.Contains("href=\"/historial-pagos\"", menu);
        Assert.DoesNotContain("href=\"/establecimientos\"", menu);
        Assert.Equal("/menu", (await navegador.GetAsync("/establecimientos")).Headers.Location?.OriginalString);
    }

    // revisado y aprobado por Marcos Escobar: the QR payment only works with USD accounts (Fase 6)
    [Fact]
    public async Task AClienteInAnotherCurrencyCannotPayWithQr()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaDe("00200001", "EUR", "267.25"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200001");

        string menu = await navegador.HtmlAsync("/menu");
        string pantalla = await navegador.HtmlAsync("/pago-qr?codigo=EUREKABANK%7CPAY%7Cabc");
        HttpResponseMessage pago = await navegador.PostAsync("/pago-qr",
            ("contenido", "EUREKABANK|PAY|abc"), ("solicitud", "x"), ("importe", "3.15"));

        Assert.Contains(SesionUsuario.QrSoloUsd, menu);
        Assert.DoesNotContain("href=\"/pago-qr\"", menu);
        Assert.Contains(SesionUsuario.QrSoloUsd, pantalla);
        Assert.Contains(SesionUsuario.QrSoloUsd, await pago.Content.ReadAsStringAsync());
        Assert.Equal(0, _app.Transporte.Llamadas("consultarQr"));
        Assert.Equal(0, _app.Transporte.Llamadas("pagarQr"));
    }

    [Fact]
    public async Task AClienteInUsdStillPaysWithQr()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string menu = await navegador.HtmlAsync("/menu");

        Assert.DoesNotContain(SesionUsuario.QrSoloUsd, menu);
    }

    // ---------- Scanner and confirmation ----------

    [Fact]
    public async Task TheScannerCarriesANewPaymentRequest()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/pago-qr");

        Assert.Matches(PatronSolicitud(), html);
        Assert.Contains("html5-qrcode@2.3.8", html);
        Assert.Contains("id=\"activar-camara\"", html);
        Assert.NotEqual(Solicitud(html), Solicitud(await navegador.HtmlAsync("/pago-qr")));
    }

    [Fact]
    public async Task TheMerchantIsShownBeforePayingAndTheSameScanKeepsItsKey()
    {
        _app.Transporte.Responder("consultarQr", SoapPagosQr.Comercio());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        string solicitud = Solicitud(await navegador.HtmlAsync("/pago-qr"));

        string html = await navegador.HtmlAsync(Confirmar(solicitud));
        string otraVez = await navegador.HtmlAsync(Confirmar(solicitud));

        Assert.Equal(SoapPagosQr.Qr, _app.Transporte.Ultima("consultarQr").Parametro("contenidoQr"));
        Assert.Contains("<dd>Monstruos SA</dd>", html);
        Assert.Contains("<dd>1799999999001</dd>", html);
        Assert.Contains("<dd>00100001</dd>", html);
        Assert.Equal(Clave(html), Clave(otraVez));
    }

    [Theory]
    [InlineData("", PagoQrController.ContenidoVacio)]
    [InlineData("EUREKABANK|PAY|no-es-uuid", CodigoQrService.FormatoInvalido)]
    public async Task AWrongContentNeverReachesTheServer(string contenido, string mensaje)
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        string solicitud = Solicitud(await navegador.HtmlAsync("/pago-qr"));

        string html = await navegador.HtmlAsync($"/pago-qr?solicitud={solicitud}&contenido={Uri.EscapeDataString(contenido)}");

        Assert.Contains(mensaje, html);
        Assert.Equal(0, _app.Transporte.Llamadas("consultarQr"));
    }

    [Fact]
    public async Task AnUnknownRequestStartsAgain()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync(Confirmar(Guid.NewGuid().ToString()));

        Assert.Contains(PagoQrController.SolicitudExpirada, html);
        Assert.Equal(0, _app.Transporte.Llamadas("consultarQr"));
    }

    [Fact]
    public async Task AnUnknownOrInactiveCodeGoesBackToTheScannerWithTheServerMessage()
    {
        _app.Transporte.Responder("consultarQr", SoapRespuestas.Error("El código QR no existe o no está activo"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        string solicitud = Solicitud(await navegador.HtmlAsync("/pago-qr"));

        string html = await navegador.HtmlAsync(Confirmar(solicitud));

        Assert.Contains("El código QR no existe o no está activo", html);
        Assert.Contains("id=\"activar-camara\"", html);
    }

    // ---------- Payment ----------

    [Fact]
    public async Task PayingSendsTheKeyRedirectsToTheReceiptAndNeverPaysTwice()
    {
        _app.Transporte.Responder("consultarQr", SoapPagosQr.Comercio());
        _app.Transporte.Responder("pagarQr", SoapPagosQr.ResultadoPago("Pago registrado correctamente",
            SoapPagosQr.Pago("PQR-000123", 45, nuevoSaldo: 444.85m)));
        _app.Transporte.Responder("consultarPago", SoapPagosQr.ResultadoPago("Consulta exitosa", SoapPagosQr.Pago("PQR-000123", 45)));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        string solicitud = Solicitud(await navegador.HtmlAsync("/pago-qr"));
        string confirmacion = Confirmar(solicitud);
        string clave = Clave(await navegador.HtmlAsync(confirmacion));

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync(confirmacion, "/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", clave), ("importe", "3,15"));

        Assert.Equal("/comprobante?referencia=PQR-000123", respuesta.Headers.Location?.OriginalString);
        PeticionSoap pago = _app.Transporte.Ultima("pagarQr");
        Assert.Equal("token-123", pago.Parametro("token"));
        Assert.Equal(SoapPagosQr.Qr, pago.Parametro("contenidoQr"));
        Assert.Equal("3.15", pago.Parametro("importe"));
        Assert.Equal(clave, pago.Parametro("claveIdempotencia"));
        Assert.Null(pago.Parametro("cuenta"));

        // The receipt shows the message and the new balance once
        string comprobante = await navegador.HtmlAsync("/comprobante?referencia=PQR-000123");
        Assert.Contains("Pago registrado correctamente", comprobante);
        Assert.Contains("<dd>444.85 USD</dd>", comprobante);
        Assert.Contains("<dd>000045</dd>", comprobante);
        Assert.Contains("<dd>3.15 USD</dd>", comprobante);
        Assert.DoesNotContain("444.85 USD", await navegador.HtmlAsync("/comprobante?referencia=PQR-000123"));

        // Back after paying: the closed request shows its receipt, and the same key is refused
        string atras = await navegador.HtmlAsync(confirmacion);
        Assert.Contains("Este pago ya fue realizado", atras);
        Assert.Contains("href=\"/comprobante?referencia=PQR-000123\"", atras);
        string otraVez = await navegador.PostHtmlAsync("/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", clave), ("importe", "3.15"));
        Assert.Contains(PagoQrController.SolicitudExpirada, otraVez);
        Assert.Equal(1, _app.Transporte.Llamadas("pagarQr"));
    }

    [Fact]
    public async Task AnInvalidAmountKeepsTheConfirmation()
    {
        _app.Transporte.Responder("consultarQr", SoapPagosQr.Comercio());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        (string solicitud, string clave, string confirmacion) = await AbrirAsync(navegador);

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync(confirmacion, "/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", clave), ("importe", "1.555"));
        string html = await respuesta.Content.ReadAsStringAsync();

        Assert.Contains(MovimientoForm.ImporteInvalido, html);
        Assert.Contains("<dd>Monstruos SA</dd>", html);
        Assert.Equal(clave, Clave(html));
        Assert.Equal(0, _app.Transporte.Llamadas("pagarQr"));
    }

    [Fact]
    public async Task AServerErrorKeepsTheSameKeyForTheRetry()
    {
        _app.Transporte.Responder("consultarQr", SoapPagosQr.Comercio());
        _app.Transporte.Responder("pagarQr", SoapRespuestas.Error("Saldo insuficiente"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        (string solicitud, string clave, string confirmacion) = await AbrirAsync(navegador);

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync(confirmacion, "/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", clave), ("importe", "9000"));
        string html = await respuesta.Content.ReadAsStringAsync();

        Assert.Contains("<p class=\"alert alert--error\" role=\"alert\">Saldo insuficiente</p>", html);
        Assert.Equal(clave, Clave(html));
        Assert.Contains("value=\"9000\"", html);
    }

    [Fact]
    public async Task ATimeoutWarnsThatThePaymentMayHaveGoneThrough()
    {
        _app.Transporte.Responder("consultarQr", SoapPagosQr.Comercio());
        _app.Transporte.Fallar("pagarQr", new TaskCanceledException("timeout", new TimeoutException()));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        (string solicitud, string clave, string confirmacion) = await AbrirAsync(navegador);

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync(confirmacion, "/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", clave), ("importe", "3.15"));

        Assert.Contains("verifique el historial de pagos antes de volver a intentarlo", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ATamperedKeyStartsAgain()
    {
        _app.Transporte.Responder("consultarQr", SoapPagosQr.Comercio());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        (string solicitud, _, string confirmacion) = await AbrirAsync(navegador);

        HttpResponseMessage malFormada = await navegador.PostDesdeAsync(confirmacion, "/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", "x"), ("importe", "3.15"));
        HttpResponseMessage otra = await navegador.PostDesdeAsync(confirmacion, "/pago-qr",
            ("contenido", SoapPagosQr.Qr), ("solicitud", solicitud), ("claveIdempotencia", Guid.NewGuid().ToString()), ("importe", "3.15"));

        Assert.Contains(PagoQrController.SolicitudInvalida, await malFormada.Content.ReadAsStringAsync());
        Assert.Contains(PagoQrController.SolicitudExpirada, await otra.Content.ReadAsStringAsync());
        Assert.Equal(0, _app.Transporte.Llamadas("pagarQr"));
    }

    [Fact]
    public async Task ARejectedTokenEndsTheSession()
    {
        _app.Transporte.Responder("consultarQr", SoapRespuestas.Error("Token inválido o sesión expirada"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        string solicitud = Solicitud(await navegador.HtmlAsync("/pago-qr"));

        HttpResponseMessage respuesta = await navegador.GetAsync(Confirmar(solicitud));

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
    }

    // ---------- Receipt ----------

    [Fact]
    public async Task AReversedPaymentShowsWhoWhenAndWhy()
    {
        _app.Transporte.Responder("consultarPago", SoapPagosQr.ResultadoPago("Consulta exitosa",
            SoapPagosQr.Pago("PQR-000123", 45, estado: "ANULADO")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/comprobante?referencia=%20PQR-000123%20");

        Assert.Equal("PQR-000123", _app.Transporte.Ultima("consultarPago").Parametro("referencia"));
        Assert.Contains("<span class=\"estado estado--off\">ANULADO</span>", html);
        Assert.Contains("<dd>Cobro duplicado</dd>", html);
        Assert.Contains("<dd>12/12/2026 12:00</dd>", html);
        Assert.Contains("id=\"imprimir\"", html);
        Assert.Contains("badge__platform--dotnet", html);
    }

    [Fact]
    public async Task AReceiptNeedsAReference()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/comprobante");

        Assert.Contains(ComprobanteController.ReferenciaVacia, html);
        Assert.Equal(0, _app.Transporte.Llamadas("consultarPago"));
    }

    [Fact]
    public async Task AnotherClientsPaymentShowsTheServerMessage()
    {
        _app.Transporte.Responder("consultarPago", SoapRespuestas.Error("Pago no encontrado"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/comprobante?referencia=PQR-999");

        Assert.Contains("<p class=\"alert alert--error\" role=\"alert\">Pago no encontrado</p>", html);
    }

    // ---------- QR image ----------

    [Fact]
    public async Task TheEmpleadoGetsThePngOfAValidContentOnly()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage png = await navegador.GetAsync("/qr.png?contenido=" + Uri.EscapeDataString(SoapPagosQr.Qr));
        HttpResponseMessage otro = await navegador.GetAsync("/qr.png?contenido=https%3A%2F%2Fejemplo.com");

        Assert.Equal(HttpStatusCode.OK, png.StatusCode);
        Assert.Equal("image/png", png.Content.Headers.ContentType?.MediaType);
        Assert.True(png.Headers.CacheControl?.Private);
        Assert.Equal(TimeSpan.FromHours(1), png.Headers.CacheControl?.MaxAge);
        byte[] bytes = await png.Content.ReadAsByteArrayAsync();
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes[..4]);
        Assert.Equal(HttpStatusCode.BadRequest, otro.StatusCode);
    }

    [Fact]
    public async Task AClienteCannotDrawQrCodes()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        HttpResponseMessage respuesta = await navegador.GetAsync("/qr.png?contenido=" + Uri.EscapeDataString(SoapPagosQr.Qr));

        Assert.Equal("/menu", respuesta.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData(" EUREKABANK|PAY|3f2504e0-4f89-11d3-9a0c-0305e82c3301 ", true)]
    [InlineData("EUREKABANK|PAY|3F2504E0-4F89-11D3-9A0C-0305E82C3301", true)]
    [InlineData("EUREKABANK|PAY|3f2504e0", false)]
    [InlineData("OTRO|PAY|3f2504e0-4f89-11d3-9a0c-0305e82c3301", false)]
    [InlineData(null, false)]
    public void ContentFormat(string? contenido, bool valido)
        => Assert.Equal(valido, CodigoQrService.EsContenidoValido(contenido));

    // ---------- Payment requests ----------

    [Fact]
    public void RequestsSurviveTheSessionAndOnlyTheLastTwentyAreKept()
    {
        var solicitudes = new SolicitudesPagoQr();
        string primera = solicitudes.Abrir();
        string clave = solicitudes.Clave(primera)!;
        for (int i = 0; i < SolicitudesPagoQr.Maximo - 1; i++)
            solicitudes.Abrir();

        SolicitudesPagoQr copia = SolicitudesPagoQr.Desde(solicitudes.Json());
        Assert.True(copia.AceptaClave(primera, clave));
        copia.Abrir();
        Assert.False(copia.EstaAbierta(primera));
        Assert.True(SolicitudesPagoQr.Desde("no es json").Abrir().Length > 0);
    }

    // ---------- helpers ----------

    private static string Confirmar(string solicitud)
        => $"/pago-qr?solicitud={solicitud}&contenido={Uri.EscapeDataString(SoapPagosQr.Qr)}";

    private static async Task<(string Solicitud, string Clave, string Confirmacion)> AbrirAsync(Navegador navegador)
    {
        string solicitud = Solicitud(await navegador.HtmlAsync("/pago-qr"));
        string confirmacion = Confirmar(solicitud);
        return (solicitud, Clave(await navegador.HtmlAsync(confirmacion)), confirmacion);
    }

    private static string Solicitud(string html) => PatronSolicitud().Match(html).Groups[1].Value;

    private static string Clave(string html)
    {
        Match m = PatronClave().Match(html);
        Assert.True(m.Success, "The confirmation has no idempotency key");
        return m.Groups[1].Value;
    }

    [GeneratedRegex("name=\"solicitud\" value=\"([0-9a-f-]{36})\"")]
    private static partial Regex PatronSolicitud();

    [GeneratedRegex("name=\"claveIdempotencia\" value=\"([0-9a-f-]{36})\"")]
    private static partial Regex PatronClave();
}
