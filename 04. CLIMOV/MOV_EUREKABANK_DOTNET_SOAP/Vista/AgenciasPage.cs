using Mapsui;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling;
using Mapsui.UI.Maui;
using MOV_EUREKABANK_DOTNET_SOAP.Config;
using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;
using NetTopologySuite.Geometries;
using Brush = Mapsui.Styles.Brush;
using Font = Mapsui.Styles.Font;
using Location = Microsoft.Maui.Devices.Sensors.Location;
using Color = Microsoft.Maui.Graphics.Color;
using Colors = Microsoft.Maui.Graphics.Colors;
using MapaColor = Mapsui.Styles.Color;
using Pen = Mapsui.Styles.Pen;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD7 Consultar agencias y ECUD8 Calcular ruta (públicas, también desde el login): mapa de OpenStreetMap con
/// Mapsui y lista sincronizados, distancia en línea recta desde la ubicación del teléfono (o un punto elegido),
/// buscador por ciudad o nombre y rutas de OSRM pedidas desde el teléfono. La ubicación nunca va al servidor.
/// </summary>
public class AgenciasPage : ContentPage
{
    private const string CampoCodigo = "codigo";
    private static readonly MapaColor ColorAgencia = MapaColor.FromString("#344C74");
    private static readonly MapaColor ColorElegida = MapaColor.FromString("#E8711A");
    private static readonly MapaColor ColorOrigen = MapaColor.FromString("#1A73E8");
    private static readonly MapaColor ColorRutaAlterna = MapaColor.FromString("#8A8F98");

    private readonly AgenciaControlador _controlador;
    private readonly Mapsui.Map _mapa = new();
    private readonly MemoryLayer _capaAgencias = new() { Name = "Agencias", Style = null };
    private readonly MemoryLayer _capaOrigen = new() { Name = "Origen", Style = null };
    private readonly MemoryLayer _capaRuta = new() { Name = "Ruta", Style = null };

    private readonly Label _estado = Bloques.Secundario("");
    private readonly CampoTexto _buscar = new() { Titulo = Textos.AgenciasBuscar, IconoDatos = Iconos.Buscar, TipoRetorno = ReturnType.Search };
    private readonly VerticalStackLayout _lista = new();
    private readonly VerticalStackLayout _sinResultados;
    private readonly Border _tarjetaLista;
    private readonly Border _tarjetaDetalle;
    private readonly Label _nombreDetalle = new() { FontSize = 18, FontFamily = "OpenSansSemibold" };
    private readonly VerticalStackLayout _datosDetalle = new();
    private readonly BotonCarga _comoLlegar = new() { Texto = Textos.AgenciasComoLlegar, Margin = new Thickness(16, 4, 16, 16) };
    private readonly VerticalStackLayout _rutas = new() { IsVisible = false };
    private readonly VerticalStackLayout _listaRutas = new();
    private readonly VerticalStackLayout _pasos = new() { Padding = new Thickness(0, 0, 0, 12) };
    private readonly AvisoError _errorRuta = new() { Margin = new Thickness(16, 0, 16, 16) };
    private readonly AvisoError _error = new() { Margin = new Thickness(0, 12, 0, 0) };
    private readonly ScrollView _panel;
    private readonly Button _miUbicacion;
    private readonly Button _elegirOrigen;

    private IReadOnlyList<Agencia> _agencias = [];
    private List<AgenciaUbicada> _visibles = [];
    private Agencia? _elegida;
    private double? _latitud;
    private double? _longitud;
    private bool _origenManual;
    private bool _eligiendoOrigen;
    private bool _cargado;
    private ResumenRutas? _resumen;
    private int _rutaElegida;

    public AgenciasPage(AgenciaControlador controlador)
    {
        _controlador = controlador;
        Title = Textos.AgenciasTitulo;
        BackgroundColor = Colores.Fondo;
        _nombreDetalle.TextColor = Colores.TextoOscuro;

        // Mapa: teselas de OSM con un User-Agent propio (política de uso de tiles.openstreetmap.org).
        var teselas = OpenStreetMap.CreateTileLayer(SoapConfig.AgenteUsuario);
        teselas.Attribution.Enabled = false;
        _mapa.Layers.Add(teselas);
        _mapa.Layers.Add(_capaRuta);
        _mapa.Layers.Add(_capaAgencias);
        _mapa.Layers.Add(_capaOrigen);
        _mapa.Tapped += AlTocarMapa;
        var control = new MapControl { Map = _mapa };
        SemanticProperties.SetDescription(control, "Mapa de agencias EurekaBank");

        var atribucion = new Label
        {
            Text = Textos.OsmAtribucion,
            FontSize = 11,
            TextColor = Colores.TextoOscuro,
            BackgroundColor = Color.FromArgb("#CCFFFFFF"),
            Padding = new Thickness(6, 2),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
        };
        atribucion.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await Launcher.Default.OpenAsync(Textos.OsmUrlCopyright)),
        });
        var zonaMapa = new Grid { Children = { control, atribucion } };

        _miUbicacion = Bloques.BotonSecundario(Textos.AgenciasMiUbicacion);
        _miUbicacion.Clicked += async (_, _) => await UbicarAsync();
        _elegirOrigen = Bloques.BotonSecundario(Textos.AgenciasElegirOrigen);
        _elegirOrigen.Clicked += async (_, _) => await ElegirOrigenAsync();
        var botones = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 12, 0, 0), ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        botones.Add(_miUbicacion, 0);
        botones.Add(_elegirOrigen, 1);
        _miUbicacion.FontSize = _elegirOrigen.FontSize = 13;

        _buscar.Margin = new Thickness(0, 16, 0, 0);
        _buscar.TextoCambiado += (_, _) => MostrarLista(false);
        var limpiar = Bloques.Boton(Textos.AgenciasLimpiarFiltro, "BotonTexto");
        limpiar.HorizontalOptions = LayoutOptions.Center;
        limpiar.Clicked += (_, _) => _buscar.Texto = "";
        _sinResultados = Bloques.EstadoVacio(AgenciasLogica.SinResultados);
        _sinResultados.Add(limpiar);
        _sinResultados.IsVisible = false;
        _tarjetaLista = Bloques.Tarjeta(new VerticalStackLayout { Children = { _lista, _sinResultados } }, 0, new Thickness(0, 12, 0, 0));

        _comoLlegar.Imagen = null;
        _comoLlegar.Pulsado += async (_, _) => await CalcularRutasAsync();
        var cabecera = new Grid { ColumnSpacing = 14, Padding = 16, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        cabecera.Add(Filas.Circulo(Iconos.Banco, Colors.White, Colores.MarcadorElegido, 44, 24), 0);
        cabecera.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { Bloques.Etiqueta("Agencia"), _nombreDetalle } }, 1);
        var tituloRutas = Bloques.Etiqueta(Textos.AgenciasIndicaciones);
        tituloRutas.Margin = new Thickness(16, 8, 16, 4);
        _rutas.Children.Add(_listaRutas);
        _rutas.Children.Add(tituloRutas);
        _rutas.Children.Add(_pasos);
        _tarjetaDetalle = Bloques.Tarjeta(new VerticalStackLayout { Children = { cabecera, _datosDetalle, _comoLlegar, _errorRuta, _rutas } }, 0, new Thickness(0, 16, 0, 0));
        _tarjetaDetalle.IsVisible = false;

        _panel = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 16, 20, 24),
                Children = { _estado, botones, _error, _buscar, _tarjetaLista, _tarjetaDetalle },
            },
        };

        var raiz = new Grid { RowDefinitions = { new RowDefinition(new GridLength(320)), new RowDefinition(GridLength.Star) } };
        raiz.Add(zonaMapa, 0, 0);
        raiz.Add(_panel, 0, 1);
        Content = raiz;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_cargado)
            return;
        _cargado = true;
        await CargarAsync();
    }

    /// <summary>ECUD7 pasos 2 a 6: agencias del servidor (sin token) y, si se puede, la ubicación del teléfono.</summary>
    private async Task CargarAsync()
    {
        _estado.Text = Textos.AgenciasBuscandoUbicacion;
        Resultado<IReadOnlyList<Agencia>> resultado;
        try
        {
            resultado = await _controlador.ListarParaMapaAsync();
        }
        catch (Exception)
        {
            resultado = Resultado<IReadOnlyList<Agencia>>.Error(Textos.ErrorInesperado);
        }
        if (!resultado.Exito)
        {
            _estado.Text = "";
            _error.Texto = resultado.Mensaje;
            return;
        }
        _agencias = resultado.Datos!;
        if (_agencias.Count == 0)
        {
            _estado.Text = "";
            _error.Texto = AgenciasLogica.SinAgencias;
            return;
        }
        DibujarAgencias();
        MostrarLista(false);
        EncuadrarTodo();
        await UbicarAsync();
    }

    /// <summary>Pide el permiso de ubicación y la posición actual; sin ella, la lista queda por ciudad.</summary>
    private async Task UbicarAsync()
    {
        _error.Texto = null;
        _estado.Text = Textos.AgenciasBuscandoUbicacion;
        _miUbicacion.IsEnabled = false;
        Location? ubicacion = null;
        try
        {
            PermissionStatus estado = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (estado != PermissionStatus.Granted)
                estado = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (estado == PermissionStatus.Granted)
            {
                ubicacion = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Medium, AgenciasLogica.TiempoEsperaOsrm))
                    ?? await Geolocation.Default.GetLastKnownLocationAsync();
            }
        }
        catch (Exception)
        {
            ubicacion = null;
        }
        _miUbicacion.IsEnabled = true;

        if (ubicacion is null || !AgenciasLogica.CoordenadasValidas(ubicacion.Latitude, ubicacion.Longitude))
        {
            _estado.Text = "";
            if (_latitud is null)
                _error.Texto = AgenciasLogica.SinUbicacion;
            return;
        }
        FijarOrigen(ubicacion.Latitude, ubicacion.Longitude, false);
    }

    private async Task ElegirOrigenAsync()
    {
        string? opcion = await DisplayActionSheetAsync(Textos.AgenciasElegirOrigen, Textos.Cancelar, null,
                                                       Textos.AgenciasTocarMapa, Textos.AgenciasUsarCoordenadas);
        if (opcion == Textos.AgenciasTocarMapa)
        {
            _eligiendoOrigen = true;
            _error.Texto = null;
            _estado.Text = Textos.AgenciasOrigenManual;
            await _panel.ScrollToAsync(0, 0, true);
        }
        else if (opcion == Textos.AgenciasUsarCoordenadas)
        {
            string? lat = await DisplayPromptAsync(Textos.AgenciasUsarCoordenadas, Textos.CampoLatitud, Textos.Aceptar, Textos.Cancelar,
                                                   "-0.1807", -1, Keyboard.Text, _latitud?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "");
            if (lat is null)
                return;
            string? lon = await DisplayPromptAsync(Textos.AgenciasUsarCoordenadas, Textos.CampoLongitud, Textos.Aceptar, Textos.Cancelar,
                                                   "-78.4678", -1, Keyboard.Text, _longitud?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "");
            if (lon is null)
                return;
            double? latitud = AgenciasLogica.LeerCoordenada(lat);
            double? longitud = AgenciasLogica.LeerCoordenada(lon);
            if (!AgenciasLogica.CoordenadasValidas(latitud, longitud))
            {
                _error.Texto = AgenciasLogica.CoordenadasInvalidas;
                return;
            }
            FijarOrigen(latitud!.Value, longitud!.Value, true);
        }
    }

    private void AlTocarMapa(object? sender, MapEventArgs e)
    {
        if (_eligiendoOrigen)
        {
            _eligiendoOrigen = false;
            (double lon, double lat) = SphericalMercator.ToLonLat(e.WorldPosition.X, e.WorldPosition.Y);
            MainThread.BeginInvokeOnMainThread(() => FijarOrigen(lat, lon, true));
            e.Handled = true;
            return;
        }
        MapInfo info = e.GetMapInfo([_capaAgencias]);
        if (info.Feature?[CampoCodigo] is string codigo && _agencias.FirstOrDefault(a => a.Codigo == codigo) is Agencia agencia)
        {
            MainThread.BeginInvokeOnMainThread(() => Seleccionar(agencia, false));
            e.Handled = true;
        }
    }

    /// <summary>ECUD7 paso 6: con el origen, la lista va de la más cercana a la más lejana y se preselecciona la primera.</summary>
    private void FijarOrigen(double latitud, double longitud, bool manual)
    {
        _latitud = latitud;
        _longitud = longitud;
        _origenManual = manual;
        _error.Texto = null;
        _estado.Text = manual ? Textos.AgenciasOrigenElegido : Textos.AgenciasConUbicacion;
        DibujarOrigen();
        MostrarLista(true);
        if (_elegida is null)
            EncuadrarTodo();
    }

    /// <summary>Ordena, filtra y dibuja la lista; si se pide, preselecciona la primera (la más cercana).</summary>
    private void MostrarLista(bool preseleccionar)
    {
        _visibles = _controlador.Ordenar(_agencias, _latitud, _longitud, _buscar.Texto);
        Filas.Llenar(_lista, _visibles.Select(FilaAgencia));
        _sinResultados.IsVisible = _visibles.Count == 0 && _agencias.Count > 0;
        if (preseleccionar && _visibles.Count > 0)
            Seleccionar(_visibles[0].Agencia, true);
        else if (_elegida is not null)
            MostrarDetalle();
    }

    private View FilaAgencia(AgenciaUbicada ubicada)
    {
        Agencia agencia = ubicada.Agencia;
        bool elegida = agencia.Codigo == _elegida?.Codigo;
        string detalle = ubicada.DistanciaKm is double km
            ? string.Format(Textos.AgenciasADistancia, agencia.Ciudad, AgenciasLogica.FormatoDistancia(km))
            : agencia.Ciudad;

        var textos = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        textos.Add(new Label { Text = agencia.Nombre, FontSize = 15, FontFamily = "OpenSansSemibold", TextColor = Colores.TextoOscuro });
        textos.Add(new Label { Text = detalle, FontSize = 13, TextColor = Colores.TextoSecundario });
        var fila = new Grid
        {
            Padding = new Thickness(16, 10, 12, 10),
            ColumnSpacing = 14,
            BackgroundColor = elegida ? Colores.PrimarioSuave : Colors.Transparent,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
        };
        fila.Add(Filas.Circulo(Iconos.Banco, elegida ? Colors.White : Colores.Primario,
                               elegida ? Colores.MarcadorElegido : Colores.PrimarioSuave, 40, 22), 0);
        fila.Add(textos, 1);
        fila.Add(new Icono { Datos = Iconos.Chevron, Color = Colores.BordeCampo }, 2);
        fila.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Seleccionar(agencia, true)) });
        SemanticProperties.SetDescription(fila, $"{agencia.Nombre}. {detalle}");
        return fila;
    }

    /// <summary>Lista y mapa sincronizados: la agencia elegida se resalta en los dos y se muestran sus datos.</summary>
    private void Seleccionar(Agencia agencia, bool desdeLista)
    {
        bool otra = agencia.Codigo != _elegida?.Codigo;
        _elegida = agencia;
        if (otra)
            LimpiarRutas();
        DibujarAgencias();
        Filas.Llenar(_lista, _visibles.Select(FilaAgencia));
        MostrarDetalle();
        (double x, double y) = SphericalMercator.FromLonLat((double)agencia.Longitud!.Value, (double)agencia.Latitud!.Value);
        _mapa.Navigator.CenterOnAndZoomTo(new MPoint(x, y), Resolucion(15), 400);
        if (!desdeLista)
            _ = DesplazarAlDetalleAsync();
    }

    private async Task DesplazarAlDetalleAsync()
    {
        await Task.Delay(50);
        await _panel.ScrollToAsync(_tarjetaDetalle, ScrollToPosition.Start, true);
    }

    private void MostrarDetalle()
    {
        if (_elegida is not Agencia agencia)
        {
            _tarjetaDetalle.IsVisible = false;
            return;
        }
        _nombreDetalle.Text = agencia.Nombre;
        var filas = new List<View>
        {
            Filas.Dato(Textos.AgenciasDireccion, agencia.Direccion),
            Filas.Dato("Ciudad", string.IsNullOrEmpty(agencia.Provincia) ? agencia.Ciudad : $"{agencia.Ciudad}, {agencia.Provincia}"),
        };
        Agregar(filas, Textos.AgenciasTelefono, agencia.Telefono);
        Agregar(filas, Textos.AgenciasCorreo, agencia.Correo);
        Agregar(filas, Textos.AgenciasHorario, agencia.Horario);
        Agregar(filas, Textos.AgenciasServicios, agencia.Servicios);
        double? distancia = _visibles.FirstOrDefault(v => v.Agencia.Codigo == agencia.Codigo)?.DistanciaKm;
        if (distancia is not null)
            filas.Add(Filas.Dato(Textos.AgenciasLineaRecta, AgenciasLogica.FormatoDistancia(distancia)));
        Filas.Llenar(_datosDetalle, filas);
        _tarjetaDetalle.IsVisible = true;
    }

    private static void Agregar(List<View> filas, string etiqueta, string? valor)
    {
        if (!string.IsNullOrWhiteSpace(valor))
            filas.Add(Filas.Dato(etiqueta, valor));
    }

    /// <summary>ECUD8: rutas de OSRM (10 s, hasta 3) desde el origen hasta la agencia elegida.</summary>
    private async Task CalcularRutasAsync()
    {
        if (_elegida is not Agencia agencia || _comoLlegar.Cargando)
            return;
        _errorRuta.Texto = null;
        if (_latitud is null)
        {
            _errorRuta.Texto = AgenciasLogica.OrigenManual;
            return;
        }
        _comoLlegar.Cargando = true;
        Resultado<ResumenRutas> resultado;
        try
        {
            resultado = await _controlador.CalcularRutasAsync(_latitud, _longitud, agencia);
        }
        catch (Exception)
        {
            resultado = Resultado<ResumenRutas>.Error(AgenciasLogica.RutaNoDisponible);
        }
        _comoLlegar.Cargando = false;
        if (agencia.Codigo != _elegida?.Codigo)
            return;
        if (!resultado.Exito)
        {
            LimpiarRutas();
            _errorRuta.Texto = resultado.Mensaje;
            return;
        }
        _resumen = resultado.Datos!;
        ElegirRuta(_resumen.Recomendada);
        EncuadrarRuta();
    }

    private void ElegirRuta(int indice)
    {
        if (_resumen is null)
            return;
        _rutaElegida = indice;
        var filas = new List<View>();
        for (int i = 0; i < _resumen.Rutas.Count; i++)
        {
            int actual = i;
            bool elegida = i == indice;
            var texto = new Label
            {
                Text = AgenciasLogica.EtiquetaRuta(_resumen.Rutas[i], i) + EtiquetasResumen(i),
                FontSize = 14,
                FontFamily = elegida ? "OpenSansSemibold" : "OpenSansRegular",
                TextColor = elegida ? Colores.Primario : Colores.TextoOscuro,
                VerticalOptions = LayoutOptions.Center,
            };
            var fila = new Grid
            {
                Padding = new Thickness(16, 10),
                ColumnSpacing = 12,
                BackgroundColor = elegida ? Colores.PrimarioSuave : Colors.Transparent,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            };
            fila.Add(new Icono { Datos = Iconos.Ruta, Color = elegida ? Colores.Primario : Colores.TextoSecundario, Tamano = 22 }, 0);
            fila.Add(texto, 1);
            fila.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => ElegirRuta(actual)) });
            filas.Add(fila);
        }
        Filas.Llenar(_listaRutas, filas);

        _pasos.Children.Clear();
        foreach (string paso in _resumen.Rutas[indice].Pasos)
        {
            _pasos.Add(new Label { Text = "• " + paso, FontSize = 13, TextColor = Colores.TextoOscuro, Margin = new Thickness(16, 2) });
        }
        _rutas.IsVisible = true;
        DibujarRutas();
    }

    /// <summary>ECUD8 paso 6: marca la ruta más rápida (recomendada) y la más corta.</summary>
    private string EtiquetasResumen(int indice)
    {
        string texto = "";
        if (indice == _resumen!.Recomendada)
            texto += " · " + Textos.AgenciasRecomendada;
        if (indice == _resumen.MasCorta)
            texto += " · " + Textos.AgenciasMasCorta;
        return texto;
    }

    private void LimpiarRutas()
    {
        _resumen = null;
        _rutas.IsVisible = false;
        _errorRuta.Texto = null;
        _capaRuta.Features = [];
        _capaRuta.FeaturesWereModified();
        _mapa.RefreshGraphics();
    }

    // ---------- Dibujo del mapa ----------

    private void DibujarAgencias()
    {
        var puntos = new List<IFeature>();
        foreach (Agencia agencia in _agencias)
        {
            bool elegida = agencia.Codigo == _elegida?.Codigo;
            (double x, double y) = SphericalMercator.FromLonLat((double)agencia.Longitud!.Value, (double)agencia.Latitud!.Value);
            var punto = new PointFeature(x, y);
            punto[CampoCodigo] = agencia.Codigo;
            punto.Styles.Add(new SymbolStyle
            {
                SymbolType = SymbolType.Ellipse,
                SymbolScale = elegida ? 0.75 : 0.55,
                Fill = new Brush(elegida ? ColorElegida : ColorAgencia),
                Outline = new Pen(MapaColor.White, 3),
            });
            punto.Styles.Add(new LabelStyle
            {
                Text = agencia.Nombre,
                ForeColor = elegida ? ColorElegida : ColorAgencia,
                BackColor = new Brush(MapaColor.FromArgb(220, 255, 255, 255)),
                Font = new Font { Size = 12, Bold = elegida },
                Offset = new Offset(0, -26),
                CollisionDetection = false,
            });
            puntos.Add(punto);
        }
        _capaAgencias.Features = puntos;
        _capaAgencias.FeaturesWereModified();
        _mapa.RefreshGraphics();
    }

    private void DibujarOrigen()
    {
        if (_latitud is null || _longitud is null)
            return;
        (double x, double y) = SphericalMercator.FromLonLat(_longitud.Value, _latitud.Value);
        var punto = new PointFeature(x, y);
        punto.Styles.Add(new SymbolStyle
        {
            SymbolType = SymbolType.Ellipse,
            SymbolScale = 0.45,
            Fill = new Brush(ColorOrigen),
            Outline = new Pen(MapaColor.White, 3),
        });
        punto.Styles.Add(new LabelStyle
        {
            Text = _origenManual ? "Punto de partida" : "Usted está aquí",
            ForeColor = ColorOrigen,
            BackColor = new Brush(MapaColor.FromArgb(220, 255, 255, 255)),
            Font = new Font { Size = 11 },
            Offset = new Offset(0, 22),
        });
        _capaOrigen.Features = [punto];
        _capaOrigen.FeaturesWereModified();
        _mapa.RefreshGraphics();
    }

    /// <summary>La ruta elegida en azul y gruesa; las alternativas en gris debajo.</summary>
    private void DibujarRutas()
    {
        if (_resumen is null)
            return;
        var lineas = new List<IFeature>();
        for (int i = 0; i < _resumen.Rutas.Count; i++)
        {
            if (i != _rutaElegida)
                lineas.Add(Linea(_resumen.Rutas[i], ColorRutaAlterna, 4));
        }
        lineas.Add(Linea(_resumen.Rutas[_rutaElegida], ColorAgencia, 6));
        _capaRuta.Features = lineas;
        _capaRuta.FeaturesWereModified();
        _mapa.RefreshGraphics();
    }

    private static GeometryFeature Linea(Ruta ruta, MapaColor color, double ancho)
    {
        Coordinate[] puntos = ruta.Puntos
            .Select(p => SphericalMercator.FromLonLat(p.Longitud, p.Latitud))
            .Select(p => new Coordinate(p.x, p.y))
            .ToArray();
        var linea = new GeometryFeature(new LineString(puntos));
        linea.Styles.Add(new VectorStyle { Line = new Pen(color, ancho) { PenStrokeCap = PenStrokeCap.Round } });
        return linea;
    }

    private void EncuadrarTodo()
    {
        var puntos = _agencias.Select(a => SphericalMercator.FromLonLat((double)a.Longitud!.Value, (double)a.Latitud!.Value)).ToList();
        if (_latitud is not null && _longitud is not null)
            puntos.Add(SphericalMercator.FromLonLat(_longitud.Value, _latitud.Value));
        Encuadrar(puntos);
    }

    private void EncuadrarRuta()
    {
        if (_resumen is null)
            return;
        Encuadrar(_resumen.Rutas[_rutaElegida].Puntos.Select(p => SphericalMercator.FromLonLat(p.Longitud, p.Latitud)).ToList());
    }

    private void Encuadrar(List<(double x, double y)> puntos)
    {
        if (puntos.Count == 0)
            return;
        double minX = puntos.Min(p => p.x), maxX = puntos.Max(p => p.x);
        double minY = puntos.Min(p => p.y), maxY = puntos.Max(p => p.y);
        double margen = Math.Max(Math.Max(maxX - minX, maxY - minY) * 0.2, 800);
        _mapa.Navigator.ZoomToBox(new MRect(minX - margen, minY - margen, maxX + margen, maxY + margen), MBoxFit.Fit, 400);
    }

    /// <summary>Resolución (metros por píxel) de un nivel de zoom de OSM.</summary>
    private static double Resolucion(int nivel) => 156543.03392804097 / Math.Pow(2, nivel);
}
