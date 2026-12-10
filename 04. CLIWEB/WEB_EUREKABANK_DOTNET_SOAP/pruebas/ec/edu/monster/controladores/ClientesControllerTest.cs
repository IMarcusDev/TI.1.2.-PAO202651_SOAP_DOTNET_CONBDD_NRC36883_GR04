using ec.edu.monster.fakes;

namespace ec.edu.monster.controladores;

/// <summary>Clientes (RF02/RF03) para el Empleado. El Cliente no ve ni usa esta pantalla.</summary>
public class ClientesControllerTest : IDisposable
{
    private const string Clave = "secreto1";
    private readonly AppPrueba _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task AnEmpleadoSeesTheClients()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarClientes", SoapRespuestas.ClientesOk(
            ("00100001", "atorres", "Ana", "Torres", "Quito", "1712345678", "ACTIVO"),
            ("00100002", "lgomez", "Luis", "Gómez", "Guayaquil", "0912345678", "ACTIVO")));

        string html = await navegador.HtmlAsync("/clientes");

        Assert.Equal("token-123", _app.Transporte.Ultima("consultarClientes").Parametro("token"));
        Assert.Contains("00100001", html);
        Assert.Contains("Ana Torres", html);
        Assert.Contains("Luis Gómez", html);
    }

    [Fact]
    public async Task AClienteIsToldTheScreenIsForEmployeesWithoutCallingTheServer()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/clientes");

        Assert.Contains("Esta pantalla es solo para empleados", html);
        Assert.Equal(0, _app.Transporte.Llamadas("consultarClientes"));
    }

    [Fact]
    public async Task AClienteCannotOpenTheRegisterForm()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();

        string html = await navegador.HtmlAsync("/clientes/nuevo");

        Assert.Contains("Esta pantalla es solo para empleados", html);
        Assert.DoesNotContain("name=\"clave\"", html);
    }

    [Fact]
    public async Task RegisteringSendsTheDataAndShowsTheNewAccount()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("registrarCliente", SoapRespuestas.RegistroClienteOk("00100099"));

        HttpResponseMessage respuesta = await navegador.PostAsync("/clientes/nuevo", CamposValidos());

        Assert.Equal("/clientes", respuesta.Headers.Location?.OriginalString);
        var peticion = _app.Transporte.Ultima("registrarCliente");
        Assert.Equal("token-123", peticion.Parametro("token"));
        Assert.Equal("00100099", peticion.Parametro("cuenta"));
        Assert.Equal("nuevo_cliente", peticion.Parametro("usuario"));
        Assert.Equal(Clave, peticion.Parametro("clave"));
        Assert.Equal("1712345678", peticion.Parametro("dni"));

        _app.Transporte.Responder("consultarClientes", SoapRespuestas.ClientesOk());
        string html = await navegador.HtmlAsync("/clientes");
        Assert.Contains("Cliente registrado. Número de cuenta: 00100099", html);
    }

    [Fact]
    public async Task ThePasswordIsNeverShownBackOnError()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("registrarCliente", SoapRespuestas.Error("registrarCliente",
            "Ya existe una cuenta, un usuario o un DNI con esos datos"));

        string html = await navegador.PostHtmlAsync("/clientes/nuevo", CamposValidos());

        Assert.Contains("Ya existe una cuenta, un usuario o un DNI con esos datos", html);
        Assert.DoesNotContain(Clave, html);
        Assert.Contains("value=\"nuevo_cliente\"", html);
    }

    [Fact]
    public async Task InvalidDataIsRejectedHereWithoutCallingTheServer()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        var campos = CamposValidos().Select(c => c.Nombre == "usuario" ? (c.Nombre, "ab") : c).ToArray();

        string html = await navegador.PostHtmlAsync("/clientes/nuevo", campos);

        Assert.Contains("entre 3 y 50 letras, números o _", html);
        Assert.Equal(0, _app.Transporte.Llamadas("registrarCliente"));
    }

    // Non-ASCII digits match .NET's \d, but the varchar columns store them as '?'
    [Theory]
    [InlineData("cuenta", "٩٩٩٩٠٠٦", "La cuenta es obligatoria y solo tiene números")]
    [InlineData("dni", "٩٩٩٩٠٠٧", "El DNI es obligatorio y solo tiene números")]
    public async Task OnlyAsciiDigitsAreAcceptedForAccountAndDni(string campo, string valor, string mensaje)
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        var campos = CamposValidos().Select(c => c.Nombre == campo ? (c.Nombre, valor) : c).ToArray();

        string html = await navegador.PostHtmlAsync("/clientes/nuevo", campos);

        Assert.Contains(mensaje, html);
        Assert.Equal(0, _app.Transporte.Llamadas("registrarCliente"));
    }

    [Theory]
    [InlineData("nombre", 101, "El nombre puede tener hasta 100 caracteres")]
    [InlineData("apellido", 101, "El apellido puede tener hasta 100 caracteres")]
    [InlineData("direccion", 201, "La dirección puede tener hasta 200 caracteres")]
    [InlineData("clave", 101, "La clave puede tener hasta 100 caracteres")]
    public async Task OverlongTextIsRejectedWithoutCallingTheServer(string campo, int largo, string mensaje)
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        var campos = CamposValidos().Select(c => c.Nombre == campo ? (c.Nombre, new string('x', largo)) : c).ToArray();

        string html = await navegador.PostHtmlAsync("/clientes/nuevo", campos);

        Assert.Contains(mensaje, html);
        Assert.Equal(0, _app.Transporte.Llamadas("registrarCliente"));
    }

    [Fact]
    public async Task TheMaximumLengthsAreStillAccepted()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("registrarCliente", SoapRespuestas.RegistroClienteOk("00100099"));
        var largos = new Dictionary<string, int> { ["nombre"] = 100, ["apellido"] = 100, ["direccion"] = 200, ["clave"] = 100 };
        var campos = CamposValidos().Select(c => largos.TryGetValue(c.Nombre, out int n) ? (c.Nombre, new string('x', n)) : c).ToArray();

        HttpResponseMessage respuesta = await navegador.PostAsync("/clientes/nuevo", campos);

        Assert.Equal("/clientes", respuesta.Headers.Location?.OriginalString);
        Assert.Equal(1, _app.Transporte.Llamadas("registrarCliente"));
    }

    [Fact]
    public async Task AnExpiredTokenOnTheListEndsTheSession()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarClientes", SoapRespuestas.Error("consultarClientes", "Token inválido o sesión expirada"));

        HttpResponseMessage respuesta = await navegador.GetAsync("/clientes");
        HttpResponseMessage menu = await navegador.GetAsync("/menu");

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
        Assert.Equal("/login", menu.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task AnExpiredTokenWhileRegisteringEndsTheSession()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("registrarCliente", SoapRespuestas.Error("registrarCliente", "Token inválido o sesión expirada"));

        HttpResponseMessage respuesta = await navegador.PostAsync("/clientes/nuevo", CamposValidos());
        HttpResponseMessage menu = await navegador.GetAsync("/menu");

        Assert.Equal("/login?expirada=1", respuesta.Headers.Location?.OriginalString);
        Assert.Equal("/login", menu.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task TheMenuShowsClientsOnlyToAnEmpleado()
    {
        Navegador empleado = _app.Navegador();
        await empleado.LoginEmpleadoAsync();
        Assert.Contains("href=\"/clientes\"", await empleado.HtmlAsync("/menu"));

        Navegador cliente = _app.Navegador();
        await cliente.LoginClienteAsync();
        Assert.DoesNotContain("href=\"/clientes\"", await cliente.HtmlAsync("/menu"));
    }

    [Fact]
    public async Task AClienteCannotPostARegistration()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginClienteAsync();
        // A Cliente's page has a form with a valid token, so the request only fails on the role check
        string pagina = await navegador.HtmlAsync("/retiro");
        string token = System.Text.RegularExpressions.Regex.Match(pagina,
            "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var campos = new List<KeyValuePair<string, string>> { new("__RequestVerificationToken", token) };
        campos.AddRange(CamposValidos().Select(c => new KeyValuePair<string, string>(c.Nombre, c.Valor)));

        HttpResponseMessage respuesta = await navegador.Cliente.PostAsync("/clientes/nuevo", new FormUrlEncodedContent(campos));

        Assert.Equal(System.Net.HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Esta pantalla es solo para empleados", await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(0, _app.Transporte.Llamadas("registrarCliente"));
    }

    [Fact]
    public async Task AServerErrorOnTheListIsShown()
    {
        Navegador navegador = _app.Navegador();
        await navegador.LoginEmpleadoAsync();
        _app.Transporte.Responder("consultarClientes", SoapRespuestas.Error("consultarClientes", "No se pudieron consultar los clientes"));

        string html = await navegador.HtmlAsync("/clientes");

        Assert.Contains("No se pudieron consultar los clientes", html);
    }

    private static (string Nombre, string Valor)[] CamposValidos() =>
    [
        ("cuenta", "00100099"),
        ("usuario", "nuevo_cliente"),
        ("clave", Clave),
        ("nombre", "Carla"),
        ("apellido", "Ruiz"),
        ("direccion", "Quito"),
        ("dni", "1712345678"),
    ];
}
