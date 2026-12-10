using System.Net;
using System.Text;
using ec.edu.monster.modelos.servicios;

namespace ec.edu.monster.modelos.servicios;

/// <summary>Frankfurter (RF12) con un manejador HTTP falso: sin red. Solo se lee la tasa; nunca se cambia nada.</summary>
public class FrankfurterProveedorTest
{
    [Fact]
    public async Task ReadsTheRateForTheRequestedPair()
    {
        var manejador = new ManejadorFalso(HttpStatusCode.OK,
            "{\"amount\":1.0,\"base\":\"USD\",\"date\":\"2026-12-08\",\"rates\":{\"EUR\":0.91912}}");
        var proveedor = Crear(manejador);

        decimal? tasa = await proveedor.TasaAsync("USD", "EUR");

        Assert.Equal(0.91912m, tasa);
        Assert.Equal("https://api.frankfurter.dev/v1/latest?base=USD&symbols=EUR", manejador.UltimaUrl);
    }

    [Fact]
    public async Task AFailedResponseHasNoRate()
    {
        var proveedor = Crear(new ManejadorFalso(HttpStatusCode.NotFound, "{\"message\":\"not found\"}"));

        Assert.Null(await proveedor.TasaAsync("USD", "EUR"));
    }

    [Fact]
    public async Task AnInvalidBodyHasNoRate()
    {
        var proveedor = Crear(new ManejadorFalso(HttpStatusCode.OK, "<html>no es json</html>"));

        Assert.Null(await proveedor.TasaAsync("USD", "EUR"));
    }

    [Fact]
    public async Task AnUnreachableServiceHasNoRate()
    {
        var proveedor = Crear(new ManejadorFalso(new HttpRequestException("sin red")));

        Assert.Null(await proveedor.TasaAsync("USD", "EUR"));
    }

    [Fact]
    public async Task AMalformedCurrencyCodeIsNotSent()
    {
        var manejador = new ManejadorFalso(HttpStatusCode.OK, "{}");
        var proveedor = Crear(manejador);

        Assert.Null(await proveedor.TasaAsync("USD&x=1", "EUR"));
        Assert.Null(manejador.UltimaUrl);
    }

    private static FrankfurterProveedor Crear(ManejadorFalso manejador)
        => new(new HttpClient(manejador) { BaseAddress = new Uri(FrankfurterProveedor.UrlBase) });

    private sealed class ManejadorFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _estado;
        private readonly string _cuerpo;
        private readonly Exception? _error;

        public ManejadorFalso(HttpStatusCode estado, string cuerpo)
        {
            _estado = estado;
            _cuerpo = cuerpo;
        }

        public ManejadorFalso(Exception error)
        {
            _estado = HttpStatusCode.OK;
            _cuerpo = "";
            _error = error;
        }

        public string? UltimaUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken token)
        {
            UltimaUrl = peticion.RequestUri?.ToString();
            if (_error is not null)
                throw _error;
            return Task.FromResult(new HttpResponseMessage(_estado)
            {
                Content = new StringContent(_cuerpo, Encoding.UTF8, "application/json"),
            });
        }
    }
}
