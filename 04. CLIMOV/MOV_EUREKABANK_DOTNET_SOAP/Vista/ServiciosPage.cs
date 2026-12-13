using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Pestaña «Servicios»: las pantallas del mashup que corresponden al perfil de la sesión (ServiciosFragment
/// del cliente Android). La administración (ECUD9, ECUD12, ECUD15) es solo del cliente web.
/// </summary>
public class ServiciosPage : PestanaPage
{
    private readonly ConversionControlador _controlador;
    private readonly VerticalStackLayout _lista = new();
    private bool? _perfilEmpleadoMostrado;

    public ServiciosPage(ConversionControlador controlador, LoginControlador login)
        : base(login, Textos.PestanaServicios)
    {
        _controlador = controlador;
        BackgroundColor = Colores.Fondo;

        var tarjeta = new Border { Margin = new Thickness(0, 16, 0, 0), Content = _lista };
        tarjeta.SetDynamicResource(StyleProperty, "Tarjeta");
        var titulo = new Label { Text = Textos.ServiciosTitulo };
        titulo.SetDynamicResource(StyleProperty, "TituloSeccion");
        var subtitulo = new Label { Text = Textos.ServiciosSubtitulo, Margin = new Thickness(0, 4, 0, 0) };
        subtitulo.SetDynamicResource(StyleProperty, "Secundario");

        Content = new ScrollView
        {
            Content = new VerticalStackLayout { Padding = 20, Children = { titulo, subtitulo, tarjeta } },
        };
    }

    protected override ControladorConSesion Controlador => _controlador;

    protected override void AlMostrar()
    {
        bool empleado = _controlador.EsEmpleado;
        if (_perfilEmpleadoMostrado == empleado)
            return;
        _perfilEmpleadoMostrado = empleado;

        var filas = new List<View>
        {
            Filas.Accion(Iconos.Divisas, Textos.ServicioConversion, Textos.ServicioConversionDetalle, () => Abrir(Rutas.Conversion)),
        };
        if (empleado)
        {
            filas.Add(Filas.Accion(Iconos.Historial, Textos.ServicioPagosEmpleado, Textos.ServicioPagosEmpleadoDetalle, () => Abrir(Rutas.HistorialPagos)));
        }
        else
        {
            filas.Add(Filas.Accion(Iconos.Qr, Textos.ServicioPagarQr, Textos.ServicioPagarQrDetalle, () => Abrir(Rutas.PagoQr)));
            filas.Add(Filas.Accion(Iconos.Historial, Textos.ServicioMisPagos, Textos.ServicioPagosDetalle, () => Abrir(Rutas.HistorialPagos)));
        }
        filas.Add(Filas.Accion(Iconos.Mapa, Textos.ServicioAgencias, Textos.ServicioAgenciasDetalle, () => Abrir(Rutas.Agencias)));
        Filas.Llenar(_lista, filas);
    }

    private static async void Abrir(string ruta) => await Shell.Current.GoToAsync(ruta);

    /// <summary>Rutas de las pantallas del mashup, registradas en <see cref="AppShell"/>.</summary>
    public static class Rutas
    {
        public const string Conversion = "conversion";
        public const string PagoQr = "pagoqr";
        public const string HistorialPagos = "historialpagos";
        public const string Agencias = "agencias";
    }
}
