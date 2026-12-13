using Microsoft.Maui.Controls.Shapes;
using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Utils;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD14 Historial de pagos con QR: el cliente ve los de su cuenta; el empleado escribe la cuenta. Al tocar un
/// pago se abre su comprobante. La anulación (ECUD15) es solo del cliente web.
/// </summary>
public class HistorialPagosPage : PestanaPage
{
    private readonly PagosControlador _controlador;
    private readonly CampoTexto _campoCuenta = new() { Titulo = Textos.CampoCuenta, IconoDatos = Iconos.Tarjeta, Teclado = Keyboard.Numeric, LargoMaximo = 8, TipoRetorno = ReturnType.Search };
    private readonly BotonCarga _consultar = new() { Texto = Textos.Consultar, Margin = new Thickness(0, 12, 0, 0) };
    private readonly VerticalStackLayout _formulario;
    private readonly VerticalStackLayout _lista = new();
    private readonly VerticalStackLayout _vacio = Bloques.EstadoVacio(Textos.PagosVacio);
    private readonly Border _tarjetaLista;
    private readonly Label _resumen;
    private readonly ActivityIndicator _cargando = new() { IsVisible = false, Margin = new Thickness(0, 24, 0, 0) };
    private readonly AvisoError _error = new() { Margin = new Thickness(0, 16, 0, 0) };
    private bool _ocupado;

    public HistorialPagosPage(PagosControlador controlador, LoginControlador login)
        : base(login, controlador.PideCuenta ? Textos.ServicioPagosEmpleado : Textos.ServicioMisPagos)
    {
        _controlador = controlador;
        BackgroundColor = Colores.Fondo;
        _cargando.Color = Colores.Primario;

        _campoCuenta.Completado += async (_, _) => await ConsultarAsync();
        _consultar.Pulsado += async (_, _) => await ConsultarAsync();
        _formulario = new VerticalStackLayout { Children = { Bloques.Tarjeta(new VerticalStackLayout { Children = { _campoCuenta, _consultar } }, 16, new Thickness(0)) } };
        _resumen = Bloques.Secundario("", new Thickness(0, 20, 0, 0));
        _tarjetaLista = Bloques.Tarjeta(new VerticalStackLayout { Children = { _lista, _vacio } }, 0, new Thickness(0, 8, 0, 0));
        _tarjetaLista.IsVisible = false;

        var refrescar = new RefreshView
        {
            Content = new ScrollView
            {
                Content = new VerticalStackLayout { Padding = 20, Children = { _formulario, _error, _cargando, _resumen, _tarjetaLista } },
            },
        };
        refrescar.Command = new Command(async () =>
        {
            await ConsultarAsync();
            refrescar.IsRefreshing = false;
        });
        refrescar.RefreshColor = Colores.Primario;
        Content = refrescar;
    }

    protected override ControladorConSesion Controlador => _controlador;

    protected override void AlMostrar()
    {
        bool empleado = _controlador.PideCuenta;
        _formulario.IsVisible = empleado;
        if (!empleado && !_tarjetaLista.IsVisible)
            _ = ConsultarAsync();
    }

    private async Task ConsultarAsync()
    {
        if (_ocupado)
            return;
        _error.Texto = null;
        string? errorCuenta = _controlador.ErrorCuenta(_campoCuenta.Texto);
        if (errorCuenta is not null)
        {
            _campoCuenta.MostrarError(errorCuenta);
            return;
        }
        _campoCuenta.QuitarFoco();

        _ocupado = true;
        _consultar.Cargando = true;
        _cargando.IsVisible = _cargando.IsRunning = !_tarjetaLista.IsVisible;
        Resultado<IReadOnlyList<Pago>> resultado;
        try
        {
            resultado = await _controlador.HistorialAsync(_campoCuenta.Texto);
        }
        catch (Exception)
        {
            resultado = Resultado<IReadOnlyList<Pago>>.Error(Textos.ErrorInesperado);
        }
        _ocupado = false;
        _consultar.Cargando = false;
        _cargando.IsVisible = _cargando.IsRunning = false;

        if (resultado.SesionExpirada)
        {
            await VolverAlLoginAsync(resultado.Mensaje);
            return;
        }
        if (!resultado.Exito)
        {
            _tarjetaLista.IsVisible = false;
            _resumen.IsVisible = false;
            _error.Texto = resultado.Mensaje;
            return;
        }
        Mostrar(resultado.Datos!);
    }

    private void Mostrar(IReadOnlyList<Pago> pagos)
    {
        _resumen.Text = pagos.Count == 1 ? "1 pago" : $"{pagos.Count} pagos";
        _resumen.IsVisible = true;
        Filas.Llenar(_lista, pagos.Select(Fila));
        _vacio.IsVisible = pagos.Count == 0;
        _tarjetaLista.IsVisible = true;
    }

    /// <summary>Comercio, referencia y fecha, importe y estado (ANULADO en rojo).</summary>
    private View Fila(Pago pago)
    {
        bool anulado = pago.EstaAnulado;
        var detalle = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        detalle.Add(new Label { Text = pago.Comercio, FontSize = 15, FontFamily = "OpenSansSemibold", TextColor = Colores.TextoOscuro, MaxLines = 1, LineBreakMode = LineBreakMode.TailTruncation });
        detalle.Add(new Label { Text = $"{pago.Referencia} · {Formato.Fecha(pago.Fecha)}", FontSize = 12, TextColor = Colores.TextoSecundario });

        var estado = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(8, 2),
            HorizontalOptions = LayoutOptions.End,
            BackgroundColor = anulado ? Colores.SalidaFondo : Colores.IngresoFondo,
            Content = new Label { Text = pago.Estado, FontSize = 11, FontFamily = "OpenSansSemibold", TextColor = anulado ? Colores.Salida : Colores.Ingreso },
        };
        var importe = new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
        importe.Add(new Label
        {
            Text = Formato.Importe(pago.Importe, pago.Moneda),
            FontSize = 15,
            FontFamily = "OpenSansSemibold",
            TextColor = anulado ? Colores.TextoSecundario : Colores.TextoOscuro,
            TextDecorations = anulado ? TextDecorations.Strikethrough : TextDecorations.None,
            HorizontalOptions = LayoutOptions.End,
        });
        importe.Add(estado);

        var fila = new Grid
        {
            Padding = new Thickness(16, 12),
            ColumnSpacing = 14,
            MinimumHeightRequest = 72,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
        };
        fila.Add(Filas.Circulo(Iconos.Qr, anulado ? Colores.Salida : Colores.Primario, anulado ? Colores.SalidaFondo : Colores.PrimarioSuave, 40, 22), 0);
        fila.Add(detalle, 1);
        fila.Add(importe, 2);
        fila.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await Navigation.PushModalAsync(new ComprobantePagoPage(pago))) });
        SemanticProperties.SetDescription(fila, $"{pago.Comercio}, {Formato.Importe(pago.Importe, pago.Moneda)}, {pago.Estado}");
        return fila;
    }
}
