using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

/// <summary>"Agencias" (RF09/RF10): mapa con las agencias, para cualquier usuario con sesión.</summary>
public class AgenciasControllerTest : IDisposable
{
    private const string LeafletJsIntegrity = "sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo=";
    private const string LeafletCssIntegrity = "sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY=";

    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task AClienteSeesTheAgenciesOnTheMap()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.AgenciasOk(
            (1, "Agencia Matriz", "Av. 10 de Agosto", "-0.2065", "-78.4918"),
            (2, "Agencia Iñaquito", "Av. Amazonas", "-0.1773", "-78.4846")));

        string html = await navegador.HtmlAsync("/agencias");

        Assert.Equal("token-123", _app.Transporte.Ultima("consultarAgencias").Parametro("token"));
        Assert.Contains("id=\"mapa\"", html);
        Assert.Contains("Agencia Matriz", html);
        Assert.Contains("Agencia Iñaquito", html);
        Assert.Contains("/js/agencias.js", html);
    }

    [Fact]
    public async Task TheMapLoadsLeafletWithItsIntegrityHashes()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.AgenciasOk((1, "Agencia Matriz", "Av. 10 de Agosto", "-0.2065", "-78.4918")));

        string html = await navegador.HtmlAsync("/agencias");

        Assert.Contains(LeafletCssIntegrity, html);
        Assert.Contains(LeafletJsIntegrity, html);
        Assert.Contains("https://unpkg.com/leaflet@1.9.4/dist/leaflet.js", html);
    }

    [Fact]
    public async Task WithoutAgenciesSaysSo()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.AgenciasOk());

        string html = await navegador.HtmlAsync("/agencias");

        Assert.Contains("No hay agencias registradas", html);
    }

    [Fact]
    public async Task AServerErrorIsShown()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.Error("consultarAgencias", "No se pudieron consultar las agencias"));

        string html = await navegador.HtmlAsync("/agencias");

        Assert.Contains("No se pudieron consultar las agencias", html);
        Assert.DoesNotContain("id=\"mapa\"", html);
    }

    [Fact]
    public async Task ThePanelToRouteToAnAgencyIsRenderedWithItsScript()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.AgenciasOk((1, "Agencia Matriz", "Av. 10 de Agosto", "-0.2065", "-78.4918")));

        string html = await navegador.HtmlAsync("/agencias");

        Assert.Contains("id=\"ruta-calcular\"", html);
        Assert.Contains("id=\"ruta-resultado\"", html);
        Assert.Contains("data-osrm=\"https://router.project-osrm.org\"", html);
        Assert.Contains("type=\"module\" src=\"/js/agencias.js\"", html);
    }

    [Fact]
    public async Task TheMenuLinksToAgencias()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/menu");

        Assert.Contains("href=\"/agencias\"", html);
    }
}
