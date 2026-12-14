using System.Net;
using ec.edu.monster.config;
using ec.edu.monster.fakes;
using ec.edu.monster.modelos.dto;
using ec.edu.monster.modelos.servicios;
using Microsoft.Extensions.Options;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Conversión de moneda (ECUD10) and transfer with a receiving currency (ECUD3, alternative flow 11):
/// the rate always comes from the server, the web client never calls the rates API.
/// </summary>
public class ConversionTest : IDisposable
{
    private readonly AppPrueba _app = new();

    public ConversionTest() => _app.Transporte.Responder("listarMonedas", SoapRespuestas.Monedas());

    public void Dispose() => _app.Dispose();

    // ---------- Conversion screen ----------

    [Fact]
    public async Task WithoutSessionGoesToLogin()
    {
        HttpResponseMessage respuesta = await _app.Navegador().GetAsync("/conversion");

        Assert.Equal("/login", respuesta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task FirstVisitShowsTheServerCurrenciesAndDoesNotConvert()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion");

        Assert.Contains("<option value=\"EUR\">EUR (Euro)</option>", html);
        Assert.Contains("JPY (Yen japonés)", html);
        Assert.Equal(0, _app.Transporte.Llamadas("convertirMonto"));
    }

    [Fact]
    public async Task CurrenciesUnavailableShowTheConnectionMessage()
    {
        _app.Transporte.Fallar("listarMonedas", new HttpRequestException("caído"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion");

        Assert.Contains($"No se pudo conectar con el servidor: http://{AppPrueba.Host}:{AppPrueba.Puerto}/ConversionWebService.svc", html);
    }

    [Fact]
    public async Task EmpleadoConvertsTheChosenAmountOfTheTypedAccount()
    {
        _app.Transporte.Responder("convertirMonto", SoapRespuestas.ConversionOk());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion?cuenta=%2000100001%20&importe=20&moneda=EUR");

        PeticionSoap peticion = _app.Transporte.Ultima("convertirMonto");
        Assert.Equal($"http://{AppPrueba.Host}:{AppPrueba.Puerto}/ConversionWebService.svc", peticion.Url);
        Assert.Equal("http://tempuri.org/IConversionWebService/convertirMonto", peticion.Accion);
        Assert.Equal("token-123", peticion.Parametro("token"));
        Assert.Equal("00100001", peticion.Parametro("cuenta"));
        Assert.Equal("20.00", peticion.Parametro("importe"));
        Assert.Equal("EUR", peticion.Parametro("monedaDestino"));
        Assert.Contains("20.00 USD = 18.48 EUR (tasa 0.92404 al 12/12/2026). Valor referencial.", html);
        Assert.Contains("<dd>480.00 USD</dd>", html);
        Assert.Contains("Tasas: Frankfurter.", html);
        // revisado y aprobado por Marcos Escobar: only the amount (and the source for an employee)
        Assert.Contains("href=\"/transferencia?importe=20.00&amp;origen=00100001\"", html);
    }

    [Fact]
    public async Task ClienteAlwaysUsesTheSessionAccountAndSeesItsBalance()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaOk());
        _app.Transporte.Responder("convertirMonto", SoapRespuestas.ConversionOk());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00100001");

        string html = await navegador.HtmlAsync("/conversion?cuenta=99999999&importe=20&moneda=EUR");

        Assert.Equal("00100001", _app.Transporte.Ultima("convertirMonto").Parametro("cuenta"));
        Assert.Contains("Saldo 379.50 USD", html);
        Assert.Contains("href=\"/transferencia?importe=20.00\"", html);
    }

    [Fact]
    public async Task FormatErrorsAreShownWithoutCallingTheServer()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion?cuenta=&importe=1.555&moneda=");

        Assert.Contains(ConversionController.CuentaVacia, html);
        Assert.Contains(MovimientoForm.ImporteInvalido, html);
        Assert.Contains(ConversionController.MonedaVacia, html);
        Assert.Equal(0, _app.Transporte.Llamadas("convertirMonto"));
    }

    [Fact]
    public async Task ServerErrorKeepsTheFormData()
    {
        _app.Transporte.Responder("convertirMonto", SoapRespuestas.Error("El importe supera el saldo disponible"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion?cuenta=00100001&importe=900&moneda=EUR");

        Assert.Contains("El importe supera el saldo disponible", html);
        Assert.Contains("value=\"900\"", html);
        Assert.Contains("<option value=\"EUR\" selected=\"selected\">", html);
        Assert.DoesNotContain("Transferir este monto", html);
    }

    [Fact]
    public async Task RateUnavailableShowsTheEcudMessage()
    {
        _app.Transporte.Responder("convertirMonto",
            SoapRespuestas.Error("No fue posible obtener el tipo de cambio, intente más tarde"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion?cuenta=00100001&importe=20&moneda=GBP");

        Assert.Contains("No fue posible obtener el tipo de cambio, intente más tarde", html);
    }

    [Fact]
    public async Task ExpiredTokenWhileConvertingEndsTheSession()
    {
        _app.Transporte.Responder("convertirMonto", SoapRespuestas.Error("Token inválido o sesión expirada"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.GetAsync("/conversion?cuenta=00100001&importe=20&moneda=EUR");
        HttpResponseMessage menu = await navegador.GetAsync("/menu");

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
        Assert.Equal("/login", menu.Headers.Location?.OriginalString);
    }

    // ---------- revisado y aprobado por Marcos Escobar: accounts in different currencies (ECUD3 alt. 11) ----------

    [Fact]
    public async Task TransferFormHasNoReceivingCurrencyAndIsPrefilledWithTheAmountOnly()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/transferencia?importe=20.00&moneda=eur&origen=00100001");

        Assert.DoesNotContain("Moneda de recepción", html);
        Assert.DoesNotContain("name=\"moneda\"", html);
        Assert.Contains("value=\"20.00\"", html);
        Assert.Contains("value=\"00100001\"", html);
    }

    [Fact]
    public async Task ClienteFormShowsTheCurrencyOfTheAccount()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaDe("00200001", "EUR", "267.25"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200001");

        string html = await navegador.HtmlAsync("/transferencia");

        Assert.Contains("Importe (EUR)", html);
    }

    [Fact]
    public async Task ReviewBetweenCurrenciesShowsWhatTheDestinationReceives()
    {
        _app.Transporte.Responder("cotizarTransferencia",
            SoapRespuestas.Cotizacion(true, "20.00", "USD", "EUR", "0.8625", "17.25"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/transferencia",
            ("paso", "revisar"), ("origen", "00100001"), ("destino", "00200001"), ("importe", "20"));

        PeticionSoap peticion = _app.Transporte.Ultima("cotizarTransferencia");
        Assert.Equal($"http://{AppPrueba.Host}:{AppPrueba.Puerto}/MovimientoWebService.svc", peticion.Url);
        Assert.Equal("http://tempuri.org/IMovimientoWebService/cotizarTransferencia", peticion.Accion);
        Assert.Equal(("00100001", "00200001", "20.00"),
            (peticion.Parametro("cuentaOrigen"), peticion.Parametro("cuentaDestino"), peticion.Parametro("importe")));
        Assert.Null(peticion.Parametro("clave"));
        Assert.Contains("¿Transferir <strong>20.00 USD</strong>", html);
        Assert.Contains("Recibirá <strong>17.25 EUR</strong>", html);
        Assert.Contains("(tasa 0.8625 al 11/12/2026)", html);
        Assert.Contains("name=\"monedaOrigen\" value=\"USD\"", html);
        Assert.Equal(0, _app.Transporte.Llamadas("registrarTransferencia"));
    }

    [Fact]
    public async Task ReviewWithTheSameCurrencyHasNoConversionNote()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/transferencia",
            ("paso", "revisar"), ("origen", "00100001"), ("destino", "00100002"), ("importe", "20"));

        Assert.Contains("Confirmar transferencia", html);
        Assert.DoesNotContain("Recibirá", html);
        Assert.Equal(0, _app.Transporte.Llamadas("convertirMonto"));
    }

    [Fact]
    public async Task QuoteErrorGoesBackToTheFormWithTheMessage()
    {
        _app.Transporte.Responder("cotizarTransferencia",
            SoapRespuestas.Error("No fue posible obtener el tipo de cambio, intente más tarde"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/transferencia",
            ("paso", "revisar"), ("origen", "00100001"), ("destino", "00200001"), ("importe", "20"));

        Assert.Contains("No fue posible obtener el tipo de cambio, intente más tarde", html);
        Assert.Contains("value=\"00200001\"", html);
        Assert.DoesNotContain("Confirmar transferencia", html);
    }

    [Fact]
    public async Task ExpiredTokenWhileQuotingEndsTheSession()
    {
        _app.Transporte.Responder("cotizarTransferencia", SoapRespuestas.Error("Token inválido o sesión expirada"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.PostAsync("/transferencia",
            ("paso", "revisar"), ("origen", "00100001"), ("destino", "00200001"), ("importe", "20"));

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task ClienteInJpyCannotTypeDecimals()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaDe("00200002", "JPY", "30000"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200002");

        string html = await navegador.PostHtmlAsync("/transferencia",
            ("paso", "revisar"), ("destino", "00200004"), ("importe", "100.50"));

        Assert.Contains(MovimientoForm.ImporteJpy, html);
        Assert.Equal(0, _app.Transporte.Llamadas("cotizarTransferencia"));
    }

    [Fact]
    public async Task ConfirmBetweenCurrenciesReceiptShowsDebitedCreditedAndTheAppliedRate()
    {
        _app.Transporte.Responder("registrarTransferencia", SoapRespuestas.TransferenciaConversionOk(9, "480.00"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00100001");

        HttpResponseMessage confirmacion = await navegador.PostAsync("/transferencia",
            ("paso", "confirmar"), ("destino", "00200001"), ("importe", "20"), ("monedaOrigen", "USD"));
        string recibo = await navegador.HtmlAsync("/transferencia");

        Assert.Equal("/transferencia", confirmacion.Headers.Location?.OriginalString);
        PeticionSoap peticion = _app.Transporte.Ultima("registrarTransferencia");
        Assert.Equal(("00100001", "00200001", "20.00", ""),
            (peticion.Parametro("cuentaOrigen"), peticion.Parametro("cuentaDestino"), peticion.Parametro("importe"),
                peticion.Parametro("clave")));
        Assert.Null(peticion.Parametro("monedaDestino"));
        Assert.Contains("<dt>Importe debitado</dt><dd>20.00 USD</dd>", recibo);
        Assert.Contains("<dt>Importe acreditado</dt><dd>17.26 EUR</dd>", recibo);
        Assert.Contains("<dt>Tasa</dt><dd>0.863 al 12/12/2026</dd>", recibo);
        Assert.Contains("<dt>Nuevo saldo</dt><dd>480.00 USD</dd>", recibo);
        Assert.DoesNotContain("<dt>Importe</dt>", recibo);
    }

    [Fact]
    public async Task SameCurrencyReceiptHasNoCreditedAmount()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaDe("00200002", "JPY", "30000"));
        _app.Transporte.Responder("registrarTransferencia",
            SoapRespuestas.MovimientoOk("Transferencia registrada correctamente", 8, "25000"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200002");

        await navegador.PostAsync("/transferencia", ("paso", "confirmar"), ("destino", "00200005"), ("importe", "5000"));
        string recibo = await navegador.HtmlAsync("/transferencia");

        Assert.Contains("<dt>Importe</dt><dd>5,000 JPY</dd>", recibo);
        Assert.Contains("<dt>Nuevo saldo</dt><dd>25,000 JPY</dd>", recibo);
        Assert.DoesNotContain("Importe acreditado", recibo);
    }

    [Fact]
    public async Task ATamperedCurrencyCodeIsIgnoredInTheReceipt()
    {
        _app.Transporte.Responder("registrarTransferencia",
            SoapRespuestas.MovimientoOk("Transferencia registrada correctamente", 8, "480.00"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.PostAsync("/transferencia", ("paso", "confirmar"), ("origen", "00100001"), ("destino", "00100002"),
            ("importe", "20"), ("clave", "123456"), ("monedaOrigen", "<b>"));
        string recibo = await navegador.HtmlAsync("/transferencia");

        Assert.Contains("<dt>Importe</dt><dd>20.00</dd>", recibo);
        Assert.DoesNotContain("&lt;b&gt;", recibo);
    }

    [Fact]
    public async Task MovementsShowTheCounterpartOfATransferBetweenCurrencies()
    {
        string consulta = SoapRespuestas.ConsultaDe("00200001", "EUR", "267.25",
            "<MovimientoDTO><NumeroMovimiento>9</NumeroMovimiento><Fecha>2026-12-12T10:00:00</Fecha>"
            + "<TipoMovimiento>Transferencia</TipoMovimiento><Accion>INGRESO</Accion><Importe>17.25</Importe>"
            + "<CuentaReferencia>00200004</CuentaReferencia><ImporteOrigen>20.00</ImporteOrigen><MonedaOrigen>USD</MonedaOrigen>"
            + "<MonedaDestino>EUR</MonedaDestino><ImporteConvertido>17.25</ImporteConvertido><Tasa>0.8625</Tasa>"
            + "<FechaTasa>2026-12-11</FechaTasa></MovimientoDTO>");
        _app.Transporte.Responder("consultarMovimientos", consulta);
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200001");

        string html = await navegador.HtmlAsync("/movimientos");

        Assert.Contains("267.25 EUR", html);
        Assert.Contains("17.25 EUR", html);
        Assert.Contains("Enviado 20.00 USD → recibido 17.25 EUR, tasa 0.8625 al 11/12/2026", html);
        Assert.DoesNotContain("Equivalente ", html);
    }

    [Fact]
    public async Task ClienteInEurDoesNotSeeEurAsTargetAndConvertsInEur()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaDe("00200001", "EUR", "267.25"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200001");

        string html = await navegador.HtmlAsync("/conversion");

        Assert.Contains("Monto (EUR)", html);
        Assert.DoesNotContain("<option value=\"EUR\"", html);
        Assert.Contains("<option value=\"JPY\">", html);
        Assert.Contains("Saldo 267.25 EUR", html);
    }

    [Fact]
    public async Task ClienteInJpyCannotConvertDecimals()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaDe("00200002", "JPY", "30000"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00200002");

        string html = await navegador.HtmlAsync("/conversion?importe=100.50&moneda=USD");

        Assert.Contains(MovimientoForm.ImporteJpy, html);
        Assert.Equal(0, _app.Transporte.Llamadas("convertirMonto"));
    }

    [Fact]
    public async Task EmpleadoSeesEveryCurrency()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/conversion");

        Assert.Contains("Monto (en la moneda de la cuenta)", html);
        Assert.Contains("<option value=\"EUR\">", html);
    }

    [Fact]
    public async Task AnAccountWithoutMovementsShowsMike()
    {
        _app.Transporte.Responder("consultarMovimientos", SoapRespuestas.ConsultaOk());
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync("00100004");

        string html = await navegador.HtmlAsync("/movimientos");

        Assert.Contains("img/monstruo_mike.png", html);
        Assert.Contains("La cuenta no tiene movimientos", html);
    }
}

// revisado y aprobado por Marcos Escobar
/// <summary>ConversionService against the fake transport: routes, bodies and answers.</summary>
public class ConversionServiceTest
{
    private readonly FakeTransporte _transporte = new();
    private readonly ConversionService _servicio;

    public ConversionServiceTest()
        => _servicio = new ConversionService(_transporte, Options.Create(new ServidorOptions { Host = "10.0.0.5", Puerto = 5171 }));

    [Fact]
    public async Task ListarMonedasReadsCodesAndNames()
    {
        _transporte.Responder("listarMonedas", SoapRespuestas.Monedas());

        ListaMonedas monedas = await _servicio.ListarMonedasAsync();

        Assert.Equal("http://10.0.0.5:5171/ConversionWebService.svc", _transporte.Ultima("listarMonedas").Url);
        Assert.True(monedas.Ok);
        Assert.Equal(["EUR (Euro)", "GBP (Libra esterlina)", "JPY (Yen japonés)"], monedas.Monedas.Select(m => m.Etiqueta));
        Assert.True(monedas.Contiene("JPY"));
        Assert.False(monedas.Contiene("USD"));
    }

    [Fact]
    public async Task ConvertirMontoReadsTheConversion()
    {
        _transporte.Responder("convertirMonto", SoapRespuestas.ConversionOk("10.83", "JPY", "161.35", "1747.42", "1221.17"));

        ResultadoConversion resultado = await _servicio.ConvertirMontoAsync("t1", "00100002", 10.83m, "JPY");

        Assert.True(resultado.Ok);
        Conversion c = resultado.Conversion!;
        // revisado y aprobado por Marcos Escobar: JPY without decimals
        Assert.Equal("1,747", c.ImporteConvertidoFormateado);
        Assert.Equal("161.35", c.TasaFormateada);
        Assert.Equal("12/12/2026", c.FechaTasaFormateada);
        Assert.Equal("1,221.17 USD", c.SaldoRestanteFormateado);
        Assert.Equal("10.83", c.ImportePlano);
    }

    [Fact]
    public async Task AnInvalidTokenIsAnExpiredSession()
    {
        _transporte.Responder("convertirMonto", SoapRespuestas.Error("Token inválido o sesión expirada"));

        ResultadoConversion resultado = await _servicio.ConvertirMontoAsync("viejo", "00100001", 10m, "EUR");

        Assert.False(resultado.Ok);
        Assert.True(resultado.SesionExpirada);
    }

    [Fact]
    public async Task AServerThatDoesNotAnswerGivesTheConnectionMessage()
    {
        ResultadoConversion resultado = await _servicio.ConvertirMontoAsync("t1", "00100001", 10m, "EUR");

        Assert.Equal("No se pudo conectar con el servidor: http://10.0.0.5:5171/ConversionWebService.svc", resultado.Mensaje);
    }

    // revisado y aprobado por Marcos Escobar
    [Theory]
    [InlineData("20.00", "USD", "17.25", "EUR", "0.8625", "2026-12-11", "Enviado 20.00 USD → recibido 17.25 EUR, tasa 0.8625 al 11/12/2026")]
    [InlineData("10.55", "EUR", "1840", "JPY", "174.4", "2026-12-11", "Enviado 10.55 EUR → recibido 1,840 JPY, tasa 174.4 al 11/12/2026")]
    [InlineData(null, "USD", "17.25", "EUR", "0.8625", "2026-12-11", "")]
    [InlineData("20.00", "USD", "17.25", "", "0.8625", "2026-12-11", "")]
    public void ContraparteFormatsTheTransferBetweenCurrencies(string? origen, string monedaOrigen, string convertido,
        string monedaDestino, string tasa, string fecha, string esperado)
        => Assert.Equal(esperado, Formatos.Contraparte(Formatos.Decimal(origen), monedaOrigen, Formatos.Decimal(convertido),
            monedaDestino, Formatos.Decimal(tasa), fecha));

    [Theory]
    [InlineData("18.48", "EUR", "0.92404", "2026-12-12", "18.48 EUR (tasa 0.92404 al 12/12/2026)")]
    [InlineData("1747.42", "JPY", "161.350000", "2026-12-11", "1,747 JPY (tasa 161.35 al 11/12/2026)")]
    [InlineData(null, "EUR", "0.9", "2026-12-12", "")]
    [InlineData("18.48", "", "0.9", "2026-12-12", "")]
    public void EquivalenteFormatsTheConversionOfAMovement(string? convertido, string moneda, string tasa, string fecha,
        string esperado)
        => Assert.Equal(esperado, Formatos.Equivalente(Formatos.Decimal(convertido), moneda, Formatos.Decimal(tasa), fecha));
}
