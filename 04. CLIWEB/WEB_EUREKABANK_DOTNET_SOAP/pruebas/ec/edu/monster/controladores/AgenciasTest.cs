using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Agencias (ECUD7, public map), its JSON for js/agencias.js and "Administrar agencias" (ECUD9,
/// Empleado only). The routes (ECUD8) are calculated in the browser and are covered by
/// pruebas/js/agencias-logica.test.js.
/// </summary>
public class AgenciasTest : IDisposable
{
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    // ---------- Public map ----------

    [Fact]
    public async Task WithoutSessionTheMapIsPublicWithALoginLinkAndNoSidebar()
    {
        string html = await _app.Navegador().HtmlAsync("/agencias");

        Assert.Contains("data-api=\"/api/agencias\"", html);
        Assert.Contains("<a class=\"btn btn--primary\" href=\"/login\">Iniciar sesión</a>", html);
        Assert.DoesNotContain("class=\"sidebar\"", html);
        Assert.Contains("leaflet@1.9.4/dist/leaflet.js", html);
        Assert.Contains("/js/agencias.js", html);
        Assert.Contains("no se envía a EurekaBank ni se guarda", html);
    }

    [Fact]
    public async Task WithSessionTheMapUsesTheNormalLayout()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/agencias");

        Assert.Contains("class=\"sidebar\"", html);
        Assert.Contains("nav__item nav__item--active\" href=\"/agencias\"", html);
        Assert.Contains("data-api=\"/api/agencias\"", html);
    }

    [Fact]
    public async Task LoginOffersTheMap()
    {
        string html = await _app.Navegador().HtmlAsync("/login");

        Assert.Contains("href=\"/agencias\">Ver agencias</a>", html);
    }

    [Fact]
    public async Task ApiReturnsTheActiveAgenciesWithNumericCoordinatesAndSkipsInvalidOnes()
    {
        _app.Transporte.Responder("listarAgenciasActivas", SoapAgencias.Lista(
            SoapAgencias.Publica("AGE001", "Agencia Centro", "Quito", -0.2201640m, -78.5123270m),
            SoapAgencias.Publica("AGE002", "Sin coordenadas", "Quito", null, null),
            SoapAgencias.Publica("AGE003", "Cero", "Quito", 0m, 0m),
            SoapAgencias.Publica("AGE004", "Fuera", "Quito", 95m, -78m),
            SoapAgencias.Publica("AGE005", "Agencia Norte", "Guayaquil", -2.19m, -79.88m, telefono: null)));

        HttpResponseMessage respuesta = await _app.Navegador().GetAsync("/api/agencias");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("no-store", respuesta.Headers.CacheControl?.ToString());
        JsonArray agencias = JsonNode.Parse(await respuesta.Content.ReadAsStringAsync())!.AsArray();
        Assert.Equal(["AGE001", "AGE005"], agencias.Select(a => a!["codigo"]!.GetValue<string>()));
        JsonNode centro = agencias[0]!;
        Assert.Equal(JsonValueKind.Number, centro["latitud"]!.GetValueKind());
        Assert.Equal(-0.2201640m, centro["latitud"]!.GetValue<decimal>());
        Assert.Equal(-78.5123270m, centro["longitud"]!.GetValue<decimal>());
        Assert.Equal("Agencia Centro", centro["nombre"]!.GetValue<string>());
        Assert.Equal("02-2500000", centro["telefono"]!.GetValue<string>());
        Assert.Null(centro["correo"]);
        Assert.True(centro.AsObject().ContainsKey("correo"));
        Assert.Null(agencias[1]!["telefono"]);
        Assert.Null(_app.Transporte.Ultima("listarAgenciasActivas").Parametro("token"));
    }

    [Fact]
    public async Task ApiAnswers503WithoutInternalDetailsWhenTheServerFails()
    {
        _app.Transporte.Fallar("listarAgenciasActivas", new HttpRequestException("caído"));

        HttpResponseMessage respuesta = await _app.Navegador().GetAsync("/api/agencias");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuesta.StatusCode);
        string cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.Equal("{\"error\":\"No se pudieron consultar las agencias\"}", cuerpo);
    }

    [Fact]
    public async Task ApiAnswers503WhenTheServerReportsAnError()
    {
        _app.Transporte.Responder("listarAgenciasActivas", SoapRespuestas.Error("Servicio no disponible"));

        HttpResponseMessage respuesta = await _app.Navegador().GetAsync("/api/agencias");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuesta.StatusCode);
    }

    // ---------- Administrar agencias: access ----------

    [Fact]
    public async Task AdminWithoutSessionGoesToLogin()
    {
        HttpResponseMessage respuesta = await _app.Navegador().GetAsync("/admin-agencias");

        Assert.Equal("/login", respuesta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task AClienteCannotAdministerAgenciesNorSeeTheEntry()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        HttpResponseMessage respuesta = await navegador.GetAsync("/admin-agencias");
        string menu = await navegador.HtmlAsync("/menu");

        Assert.Equal("/menu", respuesta.Headers.Location?.OriginalString);
        Assert.DoesNotContain("/admin-agencias", menu);
        Assert.Contains("href=\"/agencias\"", menu);
    }

    [Fact]
    public async Task TheEmpleadoSeesEveryAgencyWithItsStateAndAction()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista(
            SoapAgencias.Completa("AGE001", "Agencia Centro", "ACTIVA"),
            SoapAgencias.Completa("AGE002", "Agencia <Sur>", "INACTIVA")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/admin-agencias");

        Assert.Equal("token-123", _app.Transporte.Ultima("listarAgencias").Parametro("token"));
        Assert.Contains("<td>-0.2201640, -78.5123270</td>", html);
        Assert.Contains("<span class=\"estado estado--ok\">ACTIVA</span>", html);
        Assert.Contains("<span class=\"estado estado--off\">INACTIVA</span>", html);
        Assert.Contains("<td>12/12/2026 10:30 · monster</td>", html);
        Assert.Contains("Agencia &lt;Sur&gt;", html);
        Assert.Contains(">Desactivar</button>", html);
        Assert.Contains(">Activar</button>", html);
        Assert.Contains("nav__item nav__item--active\" href=\"/admin-agencias\"", html);
    }

    [Fact]
    public async Task AnEmptyListShowsMike()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/admin-agencias");

        Assert.Contains("Aún no hay agencias registradas", html);
        Assert.Contains("monstruo_mike.png", html);
    }

    [Fact]
    public async Task AListErrorIsShownAndTheFormStillWorks()
    {
        _app.Transporte.Fallar("listarAgencias", new HttpRequestException("caído"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.HtmlAsync("/admin-agencias");

        Assert.Contains($"No se pudo conectar con el servidor: http://{AppPrueba.Host}:{AppPrueba.Puerto}/AgenciaWebService.svc", html);
        Assert.Contains("Nueva agencia", html);
        Assert.DoesNotContain("Agencias registradas", html);
    }

    // ---------- Administrar agencias: registration ----------

    [Fact]
    public async Task InvalidDataShowsEveryErrorKeepsTheValuesAndCallsNothing()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/admin-agencias",
            ("codigo", "AG1"), ("nombre", " Agencia Centro "), ("direccion", ""), ("ciudad", "Quito"),
            ("provincia", "Pichincha"), ("latitud", "abc"), ("longitud", "-78.123456789"), ("correo", "sin-arroba"));

        Assert.Contains(AgenciaForm.CodigoInvalido, html);
        Assert.Contains("Ingrese la dirección", html);
        Assert.Contains("La latitud debe ser un número", html);
        Assert.Contains("La longitud admite como máximo 7 decimales", html);
        Assert.Contains("El correo electrónico no es válido", html);
        Assert.Contains("value=\"Agencia Centro\"", html);
        Assert.Contains("value=\"AG1\"", html);
        Assert.Equal(0, _app.Transporte.Llamadas("registrarAgencia"));
    }

    [Fact]
    public async Task AValidAgencyIsSentWithItsCoordinatesAndThePageRedirects()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        _app.Transporte.Responder("registrarAgencia",
            SoapAgencias.Resultado("Agencia registrada correctamente", SoapAgencias.Completa("AGE006", "Agencia Norte", "ACTIVA")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.PostAsync("/admin-agencias",
            ("codigo", "age006"), ("nombre", "Agencia Norte"), ("direccion", "Av. 6 de Diciembre"),
            ("ciudad", "Quito"), ("provincia", "Pichincha"), ("latitud", "-0,1234567"), ("longitud", "-78.4800000"),
            ("telefono", " "), ("correo", "norte@eurekabank.ec"), ("horario", ""), ("servicios", "Depósitos"));

        Assert.Equal("/admin-agencias", respuesta.Headers.Location?.OriginalString);
        PeticionSoap peticion = _app.Transporte.Ultima("registrarAgencia");
        Assert.Equal($"http://{AppPrueba.Host}:{AppPrueba.Puerto}/AgenciaWebService.svc", peticion.Url);
        Assert.Equal("http://tempuri.org/IAgenciaWebService/registrarAgencia", peticion.Accion);
        Assert.Equal("token-123", peticion.Parametro("token"));
        Assert.Equal("AGE006", peticion.Parametro("codigo"));
        Assert.Equal("-0.1234567", peticion.Parametro("latitud"));
        Assert.Equal("-78.4800000", peticion.Parametro("longitud"));
        Assert.Null(peticion.Parametro("telefono"));
        Assert.Null(peticion.Parametro("horario"));
        Assert.Equal("norte@eurekabank.ec", peticion.Parametro("correo"));

        // The result is shown once (Post/Redirect/Get)
        string html = await navegador.HtmlAsync("/admin-agencias");
        Assert.Contains("<p class=\"alert alert--success\" role=\"status\">Agencia registrada correctamente</p>", html);
        Assert.DoesNotContain("Agencia registrada correctamente", await navegador.HtmlAsync("/admin-agencias"));
    }

    [Fact]
    public async Task AServerErrorKeepsTheTypedValues()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        _app.Transporte.Responder("registrarAgencia", SoapRespuestas.Error("Ya existe una agencia con ese código"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/admin-agencias",
            ("codigo", "AGE001"), ("nombre", "Agencia Centro"), ("direccion", "Av. Amazonas"),
            ("ciudad", "Quito"), ("provincia", "Pichincha"), ("latitud", "-0.22"), ("longitud", "-78.51"));

        Assert.Contains("<p class=\"alert alert--error\" role=\"alert\">Ya existe una agencia con ese código</p>", html);
        Assert.Contains("value=\"Av. Amazonas\"", html);
    }

    [Fact]
    public async Task AnOkWithoutTheStoredAgencyIsNotAConfirmation()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        _app.Transporte.Responder("registrarAgencia", SoapRespuestas.Exito("Agencia registrada correctamente"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        string html = await navegador.PostHtmlAsync("/admin-agencias",
            ("codigo", "AGE001"), ("nombre", "Agencia Centro"), ("direccion", "Av. Amazonas"),
            ("ciudad", "Quito"), ("provincia", "Pichincha"), ("latitud", "-0.22"), ("longitud", "-78.51"));

        Assert.Contains("No se pudo registrar la agencia", html);
    }

    [Fact]
    public async Task ARejectedTokenEndsTheSession()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        _app.Transporte.Responder("registrarAgencia", SoapRespuestas.Error("Token inválido o sesión expirada"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.PostAsync("/admin-agencias",
            ("codigo", "AGE001"), ("nombre", "Agencia Centro"), ("direccion", "Av. Amazonas"),
            ("ciudad", "Quito"), ("provincia", "Pichincha"), ("latitud", "-0.22"), ("longitud", "-78.51"));

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
        Assert.Equal("/login", (await navegador.GetAsync("/admin-agencias")).Headers.Location?.OriginalString);
    }

    // ---------- Administrar agencias: state ----------

    [Fact]
    public async Task DeactivatingSendsTheStateAndShowsTheResultOnce()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista(SoapAgencias.Completa("AGE001", "Agencia Centro", "ACTIVA")));
        _app.Transporte.Responder("cambiarEstadoAgencia", SoapAgencias.Resultado(
            "Estado de la agencia actualizado correctamente", SoapAgencias.Completa("AGE001", "Agencia Centro", "INACTIVA")));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.PostDesdeAsync("/admin-agencias", "/admin-agencias/estado",
            ("codigo", "AGE001"), ("estado", "INACTIVA"));

        Assert.Equal("/admin-agencias", respuesta.Headers.Location?.OriginalString);
        PeticionSoap peticion = _app.Transporte.Ultima("cambiarEstadoAgencia");
        Assert.Equal("AGE001", peticion.Parametro("codigo"));
        Assert.Equal("INACTIVA", peticion.Parametro("estado"));
        Assert.Contains("alert--success\" role=\"status\">Estado de la agencia actualizado correctamente",
            await navegador.HtmlAsync("/admin-agencias"));
    }

    [Theory]
    [InlineData("", "INACTIVA", AdminAgenciasController.IndiqueAgencia)]
    [InlineData("AGE001", "BORRADA", AdminAgenciasController.EstadoInvalido)]
    public async Task ABadStateRequestIsRejectedWithoutCallingTheServer(string codigo, string estado, string mensaje)
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.PostDesdeAsync("/admin-agencias", "/admin-agencias/estado", ("codigo", codigo), ("estado", estado));

        Assert.Equal(0, _app.Transporte.Llamadas("cambiarEstadoAgencia"));
        Assert.Contains($"alert--error\" role=\"alert\">{mensaje}</p>", await navegador.HtmlAsync("/admin-agencias"));
    }

    [Fact]
    public async Task AServerStateErrorIsShownAsAnError()
    {
        _app.Transporte.Responder("listarAgencias", SoapAgencias.Lista());
        _app.Transporte.Responder("cambiarEstadoAgencia", SoapRespuestas.Error("La agencia no existe"));
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        await navegador.PostDesdeAsync("/admin-agencias", "/admin-agencias/estado", ("codigo", "AGE999"), ("estado", "ACTIVA"));

        Assert.Contains("alert--error\" role=\"alert\">La agencia no existe</p>", await navegador.HtmlAsync("/admin-agencias"));
    }

    [Fact]
    public async Task GetOfTheStateRouteGoesBackToTheList()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();

        HttpResponseMessage respuesta = await navegador.GetAsync("/admin-agencias/estado");

        Assert.Equal("/admin-agencias", respuesta.Headers.Location?.OriginalString);
    }
}

// revisado y aprobado por Marcos Escobar
/// <summary>Rules and messages of the agency form, the same as the server's.</summary>
public class AgenciaFormTest
{
    private static AgenciaForm Form(string codigo = "AGE001", string nombre = "Agencia Centro", string direccion = "Av. Amazonas",
        string ciudad = "Quito", string provincia = "Pichincha", string? telefono = null, string? correo = null,
        string latitud = "-0.2201640", string longitud = "-78.5123270", string? horario = null, string? servicios = null)
        => new(codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios);

    [Fact]
    public void AValidFormKeepsTheCodeInUpperCaseAndParsesACommaDecimal()
    {
        AgenciaForm form = Form(codigo: " age001 ", latitud: "-0,2201640");

        Assert.True(form.Valido);
        Assert.Equal("AGE001", form.Codigo);
        Assert.Equal(-0.2201640m, form.Latitud);
        Assert.Equal("age001", form.Valores["codigo"]);
    }

    [Theory]
    [InlineData("", "Ingrese el código de la agencia")]
    [InlineData("AGE01", AgenciaForm.CodigoInvalido)]
    [InlineData("XYZ001", AgenciaForm.CodigoInvalido)]
    public void CodeRules(string codigo, string mensaje)
        => Assert.Equal(mensaje, Form(codigo: codigo).Errores["codigo"]);

    [Theory]
    [InlineData("", "Ingrese la latitud")]
    [InlineData("1e5", "La latitud debe ser un número")]
    [InlineData("90.0000001", "La latitud debe estar entre -90 y 90")]
    [InlineData("123456789012345678901234567890", "La latitud debe estar entre -90 y 90")]
    [InlineData("-0.12345678", "La latitud admite como máximo 7 decimales")]
    public void LatitudeRules(string latitud, string mensaje)
        => Assert.Equal(mensaje, Form(latitud: latitud).Errores["latitud"]);

    [Fact]
    public void TrailingZerosDoNotCountAsDecimals()
        => Assert.True(Form(latitud: "-0.123456700", longitud: "-180").Valido);

    [Fact]
    public void LongitudeOutOfRange()
        => Assert.Equal("La longitud debe estar entre -180 y 180", Form(longitud: "180.5").Errores["longitud"]);

    [Fact]
    public void ZeroZeroIsRejected()
        => Assert.Equal(AgenciaForm.CoordenadasCero, Form(latitud: "0", longitud: "0.0").Errores["latitud"]);

    [Fact]
    public void RequiredTextsAndLengths()
    {
        AgenciaForm form = Form(nombre: " ", direccion: new string('x', 201), ciudad: "", provincia: "",
            telefono: new string('1', 21), horario: new string('h', 151), servicios: new string('s', 501));

        Assert.Equal("Ingrese el nombre de la agencia", form.Errores["nombre"]);
        Assert.Equal("La dirección debe tener como máximo 200 caracteres", form.Errores["direccion"]);
        Assert.Equal("Ingrese la ciudad", form.Errores["ciudad"]);
        Assert.Equal("Ingrese la provincia", form.Errores["provincia"]);
        Assert.Equal("El teléfono debe tener como máximo 20 caracteres", form.Errores["telefono"]);
        Assert.Equal("El horario debe tener como máximo 150 caracteres", form.Errores["horario"]);
        Assert.Equal("Los servicios deben tener como máximo 500 caracteres", form.Errores["servicios"]);
    }

    [Theory]
    [InlineData("norte@eurekabank.ec", true)]
    [InlineData("", true)]
    [InlineData("norte@eurekabank", false)]
    [InlineData("no tiene@x.ec", false)]
    public void EmailIsOptionalButMustBeValid(string correo, bool valido)
        => Assert.Equal(valido, Form(correo: correo).Valido);
}
