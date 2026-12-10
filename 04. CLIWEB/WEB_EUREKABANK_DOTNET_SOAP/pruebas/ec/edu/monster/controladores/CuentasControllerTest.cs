using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

/// <summary>"Mis cuentas" (RF04/RF05): solo el cliente ve su cuenta, con su saldo.</summary>
public class CuentasControllerTest : IDisposable
{
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task AClienteSeesHisAccountAndBalance()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarCuentas", SoapRespuestas.CuentaOk("00100001", "Ana Pérez", "379.50"));

        string html = await navegador.HtmlAsync("/cuentas");

        Assert.Equal("token-123", _app.Transporte.Ultima("consultarCuentas").Parametro("token"));
        Assert.Contains("00100001", html);
        Assert.Contains("Ana Pérez", html);
        Assert.Contains("$ 379.50", html);
        Assert.Contains("/css/operacion.css", html);
    }

    [Fact]
    public async Task AnEmpleadoIsToldTheScreenIsForClientsWithoutCallingTheServer()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/cuentas");

        Assert.Contains("Esta pantalla es solo para clientes", html);
        Assert.Equal(0, _app.Transporte.Llamadas("consultarCuentas"));
    }

    [Fact]
    public async Task AServerErrorIsShownAsItComes()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarCuentas", SoapRespuestas.Error("consultarCuentas", "La cuenta no existe"));

        string html = await navegador.HtmlAsync("/cuentas");

        Assert.Contains("La cuenta no existe", html);
    }

    [Fact]
    public async Task TheMenuLinksToMisCuentas()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/menu");

        Assert.Contains("href=\"/cuentas\"", html);
        Assert.Contains("Mis cuentas", html);
    }
}
