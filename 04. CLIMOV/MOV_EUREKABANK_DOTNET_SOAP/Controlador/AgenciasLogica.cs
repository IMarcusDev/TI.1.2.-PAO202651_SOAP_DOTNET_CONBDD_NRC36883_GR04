using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MOV_EUREKABANK_DOTNET_SOAP.Controlador;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Lógica pura de «Agencias y rutas» (ECUD7 y ECUD8), la misma de js/agencias-logica.js de los clientes web
/// y de AgenciasLogica.java del móvil Android: sin vistas ni red. La ubicación del usuario solo es un
/// parámetro: nunca va al servidor de EurekaBank.
/// </summary>
public static partial class AgenciasLogica
{
    public const string Osrm = "https://router.project-osrm.org/route/v1/driving/";
    public const int MaxRutas = 3;
    /// <summary>ECUD8: OSRM se espera como máximo 10 segundos.</summary>
    public static readonly TimeSpan TiempoEsperaOsrm = TimeSpan.FromSeconds(10);

    public const string SinUbicacion = "No se pudo obtener su ubicación";
    public const string SinAgencias = "No hay agencias disponibles";
    public const string SinResultados = "No se encontraron agencias";
    public const string CoordenadasInvalidas = "Ingrese coordenadas válidas";
    public const string SinRuta = "No se encontró una ruta hacia la agencia";
    public const string RutaNoDisponible = "No fue posible calcular la ruta, intente más tarde";
    public const string OrigenManual = "Toque su punto de partida en el mapa o escriba su latitud y longitud";

    private const double RadioTierraKm = 6371;
    private static readonly CultureInfo Espanol = new("es");

    [GeneratedRegex(@"^-?\d+(\.\d+)?$")]
    private static partial Regex Numero();

    /// <summary>Números dentro de rango y distintos de 0, 0 (la misma regla del servidor).</summary>
    public static bool CoordenadasValidas(double? lat, double? lon)
        => lat is double a && lon is double o && double.IsFinite(a) && double.IsFinite(o)
           && a is >= -90 and <= 90 && o is >= -180 and <= 180 && !(a == 0 && o == 0);

    /// <summary>Coordenada escrita («-0,1807» o «-0.1807») como número; null si no lo es.</summary>
    public static double? LeerCoordenada(string? texto)
    {
        string limpio = (texto ?? "").Trim().Replace(',', '.');
        return Numero().IsMatch(limpio) ? double.Parse(limpio, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>Distancia en línea recta (Haversine) en km.</summary>
    public static double DistanciaKm(double lat1, double lon1, double lat2, double lon2)
    {
        double dLat = Radianes(lat2 - lat1);
        double dLon = Radianes(lon2 - lon1);
        double h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                   + Math.Cos(Radianes(lat1)) * Math.Cos(Radianes(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * RadioTierraKm * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    private static double Radianes(double grados) => grados * Math.PI / 180;

    /// <summary>Minúsculas y sin tildes, para comparar búsquedas.</summary>
    public static string Normalizar(string? texto)
    {
        var sb = new StringBuilder();
        foreach (char c in (texto ?? "").Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().ToLowerInvariant().Trim();
    }

    private static int Comparar(string? a, string? b)
        => string.Compare(Normalizar(a), Normalizar(b), Espanol, CompareOptions.None);

    /// <summary>Solo las agencias con coordenadas válidas (las demás no van al mapa ni a la lista).</summary>
    public static List<Agencia> Validas(IEnumerable<Agencia>? agencias)
        => (agencias ?? []).Where(a => a is not null && !string.IsNullOrEmpty(a.Codigo)
                                       && CoordenadasValidas((double?)a.Latitud, (double?)a.Longitud)).ToList();

    /// <summary>ECUD7 paso 6: con distancia (km), de la más cercana a la más lejana.</summary>
    public static List<AgenciaUbicada> OrdenarPorDistancia(IEnumerable<Agencia> agencias, double lat, double lon)
    {
        var lista = agencias.Select(a => new AgenciaUbicada(a,
            DistanciaKm(lat, lon, (double)a.Latitud!.Value, (double)a.Longitud!.Value))).ToList();
        lista.Sort((x, y) =>
        {
            int porDistancia = x.DistanciaKm!.Value.CompareTo(y.DistanciaKm!.Value);
            return porDistancia != 0 ? porDistancia : Comparar(x.Agencia.Nombre, y.Agencia.Nombre);
        });
        return lista;
    }

    /// <summary>ECUD7 FA1: sin ubicación, por ciudad y nombre.</summary>
    public static List<AgenciaUbicada> OrdenarPorCiudad(IEnumerable<Agencia> agencias)
    {
        var lista = agencias.Select(a => new AgenciaUbicada(a, null)).ToList();
        lista.Sort((x, y) =>
        {
            int porCiudad = Comparar(x.Agencia.Ciudad, y.Agencia.Ciudad);
            return porCiudad != 0 ? porCiudad : Comparar(x.Agencia.Nombre, y.Agencia.Nombre);
        });
        return lista;
    }

    /// <summary>ECUD7 paso 8: las que tienen el texto en la ciudad o el nombre (sin distinguir mayúsculas ni tildes).</summary>
    public static List<AgenciaUbicada> Filtrar(IEnumerable<AgenciaUbicada> agencias, string? texto)
    {
        string buscado = Normalizar(texto);
        return buscado.Length == 0
            ? agencias.ToList()
            : agencias.Where(a => Normalizar(a.Agencia.Nombre).Contains(buscado, StringComparison.Ordinal)
                                  || Normalizar(a.Agencia.Ciudad).Contains(buscado, StringComparison.Ordinal)).ToList();
    }

    /// <summary>«850 m» o «3,4 km».</summary>
    public static string FormatoDistancia(double? km)
    {
        if (km is not double valor || !double.IsFinite(valor))
            return "";
        if (valor < 1)
            return Math.Round(valor * 1000, MidpointRounding.AwayFromZero) + " m";
        return UnDecimal(valor) + " km";
    }

    /// <summary>Segundos de OSRM como «7 min» o «1 h 5 min».</summary>
    public static string FormatoMinutos(double segundos)
    {
        long total = Math.Max(1, (long)Math.Round(segundos / 60, MidpointRounding.AwayFromZero));
        return total < 60 ? $"{total} min" : $"{total / 60} h {total % 60} min";
    }

    private static string UnDecimal(double valor)
        => Math.Round(valor, 1, MidpointRounding.AwayFromZero).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>ECUD8 paso 3: ruta en auto con alternativas; OSRM recibe longitud,latitud.</summary>
    public static string UrlRuta(double latOrigen, double lonOrigen, Agencia destino, string? baseUrl = null)
        => (baseUrl ?? Osrm) + Plano(lonOrigen) + "," + Plano(latOrigen) + ";"
           + destino.Longitud!.Value.ToString(CultureInfo.InvariantCulture) + ","
           + destino.Latitud!.Value.ToString(CultureInfo.InvariantCulture)
           + "?alternatives=" + MaxRutas + "&overview=full&steps=true&geometries=geojson";

    private static string Plano(double valor) => valor.ToString("0.###############", CultureInfo.InvariantCulture);

    /// <summary>
    /// ECUD8 pasos 4 a 7: como máximo tres rutas; la más rápida es la «Recomendada».
    /// Devuelve null si OSRM respondió NoRoute o sin rutas usables.
    /// </summary>
    /// <exception cref="ArgumentException">Si la respuesta no es de OSRM (código distinto de Ok).</exception>
    public static ResumenRutas? ResumirRutas(JsonObject? respuesta)
    {
        if (Texto(respuesta, "code") == "NoRoute")
            return null;
        if (respuesta is null || Texto(respuesta, "code") != "Ok" || respuesta["routes"] is not JsonArray routes)
            throw new ArgumentException(RutaNoDisponible);

        var rutas = new List<Ruta>();
        foreach (JsonNode? nodo in routes)
        {
            if (rutas.Count >= MaxRutas)
                break;
            if (nodo is not JsonObject r || r["geometry"] is not JsonObject geometria
                || Numero(r, "distance") is not double distancia || Numero(r, "duration") is not double duracion)
                continue;
            rutas.Add(new Ruta(distancia, duracion, Puntos(geometria), Pasos(r)));
        }
        return rutas.Count == 0 ? null : new ResumenRutas(rutas, IndiceMinimo(rutas, true), IndiceMinimo(rutas, false));
    }

    private static int IndiceMinimo(IReadOnlyList<Ruta> rutas, bool porDuracion)
    {
        int mejor = 0;
        for (int i = 1; i < rutas.Count; i++)
        {
            double actual = porDuracion ? rutas[i].DuracionS : rutas[i].DistanciaM;
            double minimo = porDuracion ? rutas[mejor].DuracionS : rutas[mejor].DistanciaM;
            if (actual < minimo)
                mejor = i;
        }
        return mejor;
    }

    /// <summary>«Ruta 1: 4,4 km · 7 min».</summary>
    public static string EtiquetaRuta(Ruta ruta, int indice)
    {
        double km = Math.Round(ruta.DistanciaM / 100, MidpointRounding.AwayFromZero) / 10.0;
        return $"Ruta {indice + 1}: {UnDecimal(km)} km · {FormatoMinutos(ruta.DuracionS)}";
    }

    private static readonly Dictionary<string, string> Verbos = new()
    {
        ["turn"] = "Gire",
        ["new name"] = "Continúe",
        ["continue"] = "Continúe",
        ["merge"] = "Incorpórese",
        ["on ramp"] = "Tome la rampa",
        ["off ramp"] = "Salga por la rampa",
        ["fork"] = "En la bifurcación, siga",
        ["end of road"] = "Al final de la vía, gire",
        ["roundabout turn"] = "En la rotonda, gire",
        ["notification"] = "Continúe",
        ["use lane"] = "Continúe por el carril",
    };

    private static readonly Dictionary<string, string> Direcciones = new()
    {
        ["uturn"] = "en U",
        ["sharp right"] = "fuertemente a la derecha",
        ["right"] = "a la derecha",
        ["slight right"] = "ligeramente a la derecha",
        ["straight"] = "recto",
        ["slight left"] = "ligeramente a la izquierda",
        ["left"] = "a la izquierda",
        ["sharp left"] = "fuertemente a la izquierda",
    };

    /// <summary>Una frase legible por paso de OSRM (ECUD8 paso 5).</summary>
    public static string Instruccion(JsonObject? paso)
    {
        JsonObject? m = paso?["maneuver"] as JsonObject;
        string tipo = Texto(m, "type") ?? "";
        string modificador = Texto(m, "modifier") ?? "";
        string nombre = Texto(paso, "name") ?? "";
        string via = nombre.Length == 0 ? "" : " por " + nombre;
        string frase;
        if (tipo == "depart")
            frase = "Inicie el recorrido" + via;
        else if (tipo == "arrive")
            return "Llegue a la agencia";
        else if (tipo is "roundabout" or "rotary" or "exit roundabout" or "exit rotary")
        {
            int salida = (int)(Numero(m, "exit") ?? 0);
            frase = "En la rotonda, tome la " + (salida > 0 ? salida + "ª " : "") + "salida" + via;
        }
        else if (modificador == "uturn")
            frase = "Dé la vuelta en U" + via;
        else if (modificador == "straight")
            frase = "Siga recto" + via;
        else
        {
            string direccion = Direcciones.TryGetValue(modificador, out string? d) ? " " + d : "";
            string verbo = Verbos.TryGetValue(tipo, out string? v) ? v : "Continúe";
            frase = verbo + direccion + via;
        }
        double distancia = Numero(paso, "distance") ?? 0;
        return distancia > 0 ? $"{frase} ({FormatoDistancia(distancia / 1000)})" : frase;
    }

    private static List<string> Pasos(JsonObject ruta)
    {
        var lista = new List<string>();
        if (ruta["legs"] is not JsonArray tramos)
            return lista;
        foreach (JsonNode? tramo in tramos)
        {
            if (tramo?["steps"] is JsonArray pasos)
                lista.AddRange(pasos.Select(p => Instruccion(p as JsonObject)));
        }
        return lista;
    }

    /// <summary>GeoJSON LineString ([longitud, latitud]) como (latitud, longitud).</summary>
    private static List<(double Latitud, double Longitud)> Puntos(JsonObject geometria)
    {
        var lista = new List<(double, double)>();
        if (geometria["coordinates"] is not JsonArray coordenadas)
            return lista;
        foreach (JsonNode? punto in coordenadas)
        {
            if (punto is JsonArray par && par.Count >= 2 && Valor(par[0]) is double lon && Valor(par[1]) is double lat)
                lista.Add((lat, lon));
        }
        return lista;
    }

    private static string? Texto(JsonObject? objeto, string nombre)
        => objeto?[nombre] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;

    private static double? Numero(JsonObject? objeto, string nombre) => Valor(objeto?[nombre]);

    private static double? Valor(JsonNode? nodo)
        => nodo is JsonValue v && v.GetValueKind() == JsonValueKind.Number ? v.Deserialize<double>() : null;
}
