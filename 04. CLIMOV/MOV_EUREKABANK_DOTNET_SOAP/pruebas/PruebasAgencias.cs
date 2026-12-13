using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Integracion;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using System.Net;
using System.Text.Json.Nodes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Pruebas;

// revisado y aprobado por Marcos Escobar
/// <summary>ECUD7 y ECUD8: las mismas pruebas de agencias-logica.js (web) y AgenciasLogicaTest (Android). Sin red.</summary>
public static class PruebasAgencias
{
    private const double Lat = -0.1807;
    private const double Lon = -78.4678;

    private static Agencia Agencia(string codigo, string nombre, string ciudad, string lat, string lon)
        => new(codigo, nombre, "Av. Amazonas", ciudad, "Pichincha", "", "", "", "",
               decimal.Parse(lat, System.Globalization.CultureInfo.InvariantCulture),
               decimal.Parse(lon, System.Globalization.CultureInfo.InvariantCulture));

    private static readonly List<Agencia> Agencias =
    [
        Agencia("AGE003", "Agencia Cumbayá", "Quito", "-0.2016", "-78.4324"),
        Agencia("AGE001", "Agencia Centro", "Quito", "-0.2202", "-78.5123"),
        Agencia("AGE004", "Agencia Malecón", "Guayaquil", "-2.1962", "-79.8862"),
        Agencia("AGE002", "Agencia Norte", "Quito", "-0.1518", "-78.4841"),
        Agencia("AGE009", "Sin coordenadas", "Quito", "0", "0"),
    ];

    private static string Codigos(IEnumerable<AgenciaUbicada> lista) => string.Join(",", lista.Select(a => a.Agencia.Codigo));

    private static JsonObject Ruta(double distancia, double duracion) => new()
    {
        ["distance"] = distancia,
        ["duration"] = duracion,
        ["geometry"] = new JsonObject { ["type"] = "LineString", ["coordinates"] = new JsonArray(new JsonArray(-78.46, -0.18), new JsonArray(-78.51, -0.22)) },
        ["legs"] = new JsonArray(new JsonObject
        {
            ["steps"] = new JsonArray(
                new JsonObject { ["maneuver"] = new JsonObject { ["type"] = "depart" }, ["name"] = "Av. Amazonas", ["distance"] = 1200 },
                new JsonObject { ["maneuver"] = new JsonObject { ["type"] = "turn", ["modifier"] = "left" }, ["name"] = "Av. Colón", ["distance"] = 300 },
                new JsonObject { ["maneuver"] = new JsonObject { ["type"] = "arrive" }, ["name"] = "", ["distance"] = 0 }),
        }),
    };

    private static JsonObject Osrm(params JsonObject[] rutas) => new() { ["code"] = "Ok", ["routes"] = new JsonArray(rutas) };

    /// <summary>Manejador HTTP que no abre conexiones: responde lo indicado y guarda la última petición.</summary>
    private sealed class HttpFalso(HttpStatusCode codigo, string cuerpo) : HttpMessageHandler
    {
        public HttpRequestMessage? Ultima { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancelacion)
        {
            Ultima = peticion;
            return Task.FromResult(new HttpResponseMessage(codigo) { Content = new StringContent(cuerpo) });
        }
    }

    private sealed class RutasQueNoSeLlaman : IProveedorRutas
    {
        public Task<Resultado<ResumenRutas>> CalcularAsync(double latitudOrigen, double longitudOrigen, Agencia destino)
            => throw new FalloPrueba("no debía llamar a OSRM");
    }

    private sealed class AgenciasFalsas(Resultado<IReadOnlyList<Agencia>> respuesta) : IAgenciaRepositorio
    {
        public Task<Resultado<IReadOnlyList<Agencia>>> ListarAgenciasActivasAsync() => Task.FromResult(respuesta);
    }

    public static Ejecutor Crear()
    {
        var e = new Ejecutor();

        e.Caso("Haversine: Quito–Guayaquil son unos 270 km", () =>
        {
            double km = AgenciasLogica.DistanciaKm(Lat, Lon, -2.1962, -79.8862);
            Afirmar.Verdadero(km is > 265 and < 275, km.ToString());
            Afirmar.Igual(0d, AgenciasLogica.DistanciaKm(Lat, Lon, Lat, Lon));
        });
        e.Caso("Las agencias con coordenadas inválidas quedan fuera", () =>
        {
            Afirmar.Igual(4, AgenciasLogica.Validas(Agencias).Count);
            Afirmar.Igual(0, AgenciasLogica.Validas(null).Count);
        });
        e.Caso("Con ubicación: de la más cercana a la más lejana, con distancia", () =>
        {
            var lista = AgenciasLogica.OrdenarPorDistancia(AgenciasLogica.Validas(Agencias), Lat, Lon);
            Afirmar.Igual("AGE002,AGE003,AGE001,AGE004", Codigos(lista));
            Afirmar.Verdadero(lista[0].DistanciaKm < lista[1].DistanciaKm, "la primera es la más cercana");
        });
        e.Caso("Sin ubicación: por ciudad y nombre", () =>
            Afirmar.Igual("AGE004,AGE001,AGE003,AGE002", Codigos(AgenciasLogica.OrdenarPorCiudad(AgenciasLogica.Validas(Agencias)))));
        e.Caso("Búsqueda por ciudad o nombre sin mayúsculas ni tildes", () =>
        {
            var lista = AgenciasLogica.OrdenarPorCiudad(AgenciasLogica.Validas(Agencias));
            Afirmar.Igual("AGE003", Codigos(AgenciasLogica.Filtrar(lista, "cumbaya")));
            Afirmar.Igual("AGE004", Codigos(AgenciasLogica.Filtrar(lista, "GUAYA")));
            Afirmar.Igual(4, AgenciasLogica.Filtrar(lista, "  ").Count);
            Afirmar.Igual(0, AgenciasLogica.Filtrar(lista, "Cuenca").Count);
        });
        e.Caso("Coordenadas escritas: coma o punto, y se revisa el rango", () =>
        {
            Afirmar.Igual(-0.1807, AgenciasLogica.LeerCoordenada("-0,1807"));
            Afirmar.Nulo(AgenciasLogica.LeerCoordenada("abc"));
            Afirmar.Verdadero(AgenciasLogica.CoordenadasValidas(-0.18, -78.46), "válidas");
            Afirmar.Falso(AgenciasLogica.CoordenadasValidas(91, 0), "latitud fuera de rango");
            Afirmar.Falso(AgenciasLogica.CoordenadasValidas(0, -181), "longitud fuera de rango");
            Afirmar.Falso(AgenciasLogica.CoordenadasValidas(0, 0), "0, 0");
            Afirmar.Falso(AgenciasLogica.CoordenadasValidas(null, -78), "sin latitud");
            Afirmar.Igual("Ingrese coordenadas válidas", AgenciasLogica.CoordenadasInvalidas);
        });
        e.Caso("Formatos de distancia y tiempo", () =>
        {
            Afirmar.Igual("850 m", AgenciasLogica.FormatoDistancia(0.85));
            Afirmar.Igual("3,4 km", AgenciasLogica.FormatoDistancia(3.44));
            Afirmar.Igual("", AgenciasLogica.FormatoDistancia(null));
            Afirmar.Igual("7 min", AgenciasLogica.FormatoMinutos(420));
            Afirmar.Igual("1 h 5 min", AgenciasLogica.FormatoMinutos(3900));
        });
        e.Caso("URL de OSRM: longitud,latitud y hasta tres rutas", () =>
            Afirmar.Igual("https://router.project-osrm.org/route/v1/driving/-78.4678,-0.1807;-78.5123,-0.2202"
                          + "?alternatives=3&overview=full&steps=true&geometries=geojson",
                          AgenciasLogica.UrlRuta(Lat, Lon, Agencias[1])));
        e.Caso("La más rápida es la recomendada y la más corta puede ser otra", () =>
        {
            ResumenRutas r = AgenciasLogica.ResumirRutas(Osrm(Ruta(5200, 900), Ruta(4400, 720), Ruta(3900, 960), Ruta(9000, 2000)))!;
            Afirmar.Igual(3, r.Rutas.Count);
            Afirmar.Igual(1, r.Recomendada);
            Afirmar.Igual(2, r.MasCorta);
            Afirmar.Igual("Ruta 2: 4,4 km · 12 min", AgenciasLogica.EtiquetaRuta(r.Rutas[1], 1));
            Afirmar.Igual("Inicie el recorrido por Av. Amazonas (1,2 km)|Gire a la izquierda por Av. Colón (300 m)|Llegue a la agencia",
                          string.Join("|", r.Rutas[0].Pasos));
            Afirmar.Igual(-0.18, r.Rutas[0].Puntos[0].Latitud);
        });
        e.Caso("Una sola ruta es la recomendada y la más corta", () =>
        {
            ResumenRutas r = AgenciasLogica.ResumirRutas(Osrm(Ruta(4400, 720)))!;
            Afirmar.Igual(1, r.Rutas.Count);
            Afirmar.Igual(0, r.Recomendada);
            Afirmar.Igual(0, r.MasCorta);
        });
        e.Caso("Sin ruta por carretera y errores de OSRM se distinguen", () =>
        {
            Afirmar.Nulo(AgenciasLogica.ResumirRutas(new JsonObject { ["code"] = "NoRoute" }));
            Afirmar.Nulo(AgenciasLogica.ResumirRutas(Osrm()));
            try
            {
                AgenciasLogica.ResumirRutas(new JsonObject { ["code"] = "InvalidQuery" });
                throw new FalloPrueba("debía fallar");
            }
            catch (ArgumentException ex)
            {
                Afirmar.Igual("No fue posible calcular la ruta, intente más tarde", ex.Message);
            }
        });
        e.Caso("La rotonda dice la salida", () =>
            Afirmar.Igual("En la rotonda, tome la 2ª salida por Av. 6 de Diciembre", AgenciasLogica.Instruccion(new JsonObject
            {
                ["maneuver"] = new JsonObject { ["type"] = "roundabout", ["exit"] = 2 }, ["name"] = "Av. 6 de Diciembre", ["distance"] = 0,
            })));
        e.Caso("Recto y vuelta en U se leen natural", () =>
        {
            Afirmar.Igual("Siga recto (77 m)", AgenciasLogica.Instruccion(new JsonObject
            {
                ["maneuver"] = new JsonObject { ["type"] = "turn", ["modifier"] = "straight" }, ["name"] = "", ["distance"] = 77,
            }));
            Afirmar.Igual("Dé la vuelta en U por Av. 6 de Diciembre (18 m)", AgenciasLogica.Instruccion(new JsonObject
            {
                ["maneuver"] = new JsonObject { ["type"] = "continue", ["modifier"] = "uturn" }, ["name"] = "Av. 6 de Diciembre", ["distance"] = 18,
            }));
        });
        e.Caso("Controlador: ordena, filtra y no pide rutas sin un origen válido", async () =>
        {
            var controlador = new AgenciaControlador(new AgenciasFalsas(Resultado<IReadOnlyList<Agencia>>.Ok(Agencias, "ok")), new RutasQueNoSeLlaman());

            Afirmar.Igual("AGE002,AGE003,AGE001", Codigos(controlador.Ordenar(Agencias, Lat, Lon, "quito")));
            Afirmar.Igual("AGE004", controlador.Ordenar(Agencias, null, null, "")[0].Agencia.Codigo);
            Afirmar.Igual("Ingrese coordenadas válidas", (await controlador.CalcularRutasAsync(0, 0, Agencias[0])).Mensaje);
            Afirmar.Igual(4, (await controlador.ListarParaMapaAsync()).Datos!.Count);
        });
        e.Caso("OSRM: respuesta Ok con User-Agent propio y la URL de la ruta", async () =>
        {
            var http = new HttpFalso(HttpStatusCode.OK, Osrm(Ruta(4400, 720)).ToJsonString());
            var proveedor = new OsrmProveedor(OsrmProveedor.CrearCliente("EurekaBank-Movil/1.0 (ESPE NRC36883)", http));

            Resultado<ResumenRutas> r = await proveedor.CalcularAsync(Lat, Lon, Agencias[1]);

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual(1, r.Datos!.Rutas.Count);
            Afirmar.Contiene("EurekaBank-Movil/1.0", http.Ultima!.Headers.UserAgent.ToString());
            Afirmar.EmpiezaCon(AgenciasLogica.Osrm + "-78.4678,-0.1807;", http.Ultima.RequestUri!.ToString());
        });
        e.Caso("OSRM: NoRoute → sin ruta; error 500 o tiempo agotado → ruta no disponible", async () =>
        {
            var sinRuta = new OsrmProveedor(OsrmProveedor.CrearCliente("x", new HttpFalso(HttpStatusCode.BadRequest, """{"code":"NoRoute"}""")));
            var caido = new OsrmProveedor(OsrmProveedor.CrearCliente("x", new HttpFalso(HttpStatusCode.InternalServerError, "<html>")));

            Afirmar.Igual(AgenciasLogica.SinRuta, (await sinRuta.CalcularAsync(Lat, Lon, Agencias[1])).Mensaje);
            Afirmar.Igual(AgenciasLogica.RutaNoDisponible, (await caido.CalcularAsync(Lat, Lon, Agencias[1])).Mensaje);
        });

        return e;
    }
}
