using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

/// <summary>Equivalente informativo del saldo en EUR (RF12). Nunca cambia el saldo mostrado.</summary>
public class CuentasDivisasTest : IDisposable
{
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task AClienteSeesTheBalanceInEurAsAnInformativeEquivalent()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarCuentas", SoapRespuestas.CuentaOk("00100001", "Ana Torres", "500.00"));
        _app.Divisas.Responder(0.91912m);

        string html = await navegador.HtmlAsync("/cuentas");

        Assert.Contains("$ 500.00", html);
        Assert.Contains("€ 459.56", html);
        Assert.Contains("Equivalente informativo", html);
        Assert.Equal([("USD", "EUR")], _app.Divisas.Consultas);
    }

    [Fact]
    public async Task WhenTheRateServiceFailsTheBalanceStaysAndSaysSo()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarCuentas", SoapRespuestas.CuentaOk("00100001", "Ana Torres", "500.00"));
        _app.Divisas.Fallar();

        string html = await navegador.HtmlAsync("/cuentas");

        Assert.Contains("$ 500.00", html);
        Assert.Contains("No se pudo consultar la cotización", html);
        Assert.Contains("Su saldo no se modifica", html);
        Assert.DoesNotContain("€", html);
    }

    [Fact]
    public async Task AnEmpleadoNeverTriggersAConversion()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.HtmlAsync("/cuentas");

        Assert.Empty(_app.Divisas.Consultas);
    }
}
