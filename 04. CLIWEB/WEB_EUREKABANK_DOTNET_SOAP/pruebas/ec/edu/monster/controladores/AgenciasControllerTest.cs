using System.Net;
using System.Text.Json;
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
        Assert.Contains("id=\"ruta-buscar\"", html);
        Assert.Contains("id=\"ruta-recomendacion\"", html);
        Assert.Contains("id=\"ruta-resultado\"", html);
        Assert.Contains("data-osrm=\"https://router.project-osrm.org\"", html);
        Assert.Contains("type=\"module\" src=\"/js/agencias.js\"", html);
    }

    [Fact]
    public async Task TheAgenciesAreAlsoServedAsJson()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.AgenciasOk(
            (1, "Agencia Matriz", "Av. 10 de Agosto", "-0.2065", "-78.4918"),
            (2, "Agencia Iñaquito", "Av. Amazonas", "-0.1773", "-78.4846")));

        HttpResponseMessage respuesta = await navegador.GetAsync("/agencias/json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("token-123", _app.Transporte.Ultima("consultarAgencias").Parametro("token"));
        using JsonDocument json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.Equal(2, json.RootElement.GetArrayLength());
        JsonElement primera = json.RootElement[0];
        Assert.Equal(1, primera.GetProperty("id").GetInt32());
        Assert.Equal("Agencia Matriz", primera.GetProperty("nombre").GetString());
        Assert.Equal("Av. 10 de Agosto", primera.GetProperty("direccion").GetString());
        Assert.Equal(-0.2065, primera.GetProperty("latitud").GetDouble());
        Assert.Equal(-78.4918, primera.GetProperty("longitud").GetDouble());
        Assert.Equal("Agencia Iñaquito", json.RootElement[1].GetProperty("nombre").GetString());
    }

    [Fact]
    public async Task TheJsonReportsAServerErrorWithItsMessage()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.Error("consultarAgencias", "No se pudieron consultar las agencias"));

        HttpResponseMessage respuesta = await navegador.GetAsync("/agencias/json");

        Assert.Equal(HttpStatusCode.BadGateway, respuesta.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("No se pudieron consultar las agencias", json.RootElement.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task TheJsonAnswers401WhenTheSessionExpired()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        _app.Transporte.Responder("consultarAgencias", SoapRespuestas.Error("consultarAgencias", "Token inválido o sesión expirada"));

        HttpResponseMessage respuesta = await navegador.GetAsync("/agencias/json");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task TheJsonNeedsALoggedInUser()
    {
        Navegador navegador = _app.Navegador();

        HttpResponseMessage respuesta = await navegador.GetAsync("/agencias/json");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Equal(0, _app.Transporte.Llamadas("consultarAgencias"));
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
