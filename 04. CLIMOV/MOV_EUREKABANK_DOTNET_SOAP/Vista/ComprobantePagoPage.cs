using Microsoft.Maui.Controls.Shapes;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Utils;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD13 paso 12 y ECUD14: comprobante de un pago con QR (referencia, fecha, comercio, RUC, cuenta, importe,
/// N.º de movimiento y estado). Hoja inferior como el comprobante de las operaciones.
/// </summary>
public class ComprobantePagoPage : ContentPage
{
    public ComprobantePagoPage(Pago pago)
    {
        BackgroundColor = Color.FromArgb("#66000000");
        Shell.SetPresentationMode(this, PresentationMode.ModalAnimated);

        var datos = new VerticalStackLayout();
        Filas.Llenar(datos, ComprobantePagoPage.Datos(pago));

        var listo = Bloques.Boton(Textos.Cerrar);
        listo.Margin = new Thickness(0, 20, 0, 0);
        listo.Clicked += async (_, _) => await CerrarAsync();

        bool anulado = pago.EstaAnulado;
        var hoja = new Border
        {
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(24, 24, 0, 0) },
            Padding = new Thickness(24, 12, 24, 24),
            VerticalOptions = LayoutOptions.End,
            Content = new VerticalStackLayout
            {
                Children =
                {
                    new BoxView { WidthRequest = 36, HeightRequest = 4, CornerRadius = 2, Color = Colores.BordeTarjeta, HorizontalOptions = LayoutOptions.Center },
                    new Border
                    {
                        Margin = new Thickness(0, 20, 0, 0),
                        WidthRequest = 64,
                        HeightRequest = 64,
                        StrokeThickness = 0,
                        StrokeShape = new Ellipse(),
                        BackgroundColor = anulado ? Colores.SalidaFondo : Colores.PrimarioSuave,
                        HorizontalOptions = LayoutOptions.Center,
                        Content = new Icono { Datos = Iconos.Recibo, Color = anulado ? Colores.Salida : Colores.Primario, Tamano = 32 },
                    },
                    new Label
                    {
                        Text = Textos.ComprobantePago,
                        FontSize = 16,
                        TextColor = Colores.TextoSecundario,
                        HorizontalTextAlignment = TextAlignment.Center,
                        Margin = new Thickness(0, 12, 0, 0),
                    },
                    new Label
                    {
                        Text = Formato.Importe(pago.Importe, pago.Moneda),
                        FontSize = 30,
                        FontFamily = "OpenSansSemibold",
                        TextColor = anulado ? Colores.TextoSecundario : Colores.TextoOscuro,
                        TextDecorations = anulado ? TextDecorations.Strikethrough : TextDecorations.None,
                        HorizontalTextAlignment = TextAlignment.Center,
                        Margin = new Thickness(0, 4, 0, 16),
                    },
                    new Border
                    {
                        BackgroundColor = Colors.White,
                        Stroke = Colores.BordeTarjeta,
                        StrokeThickness = 1,
                        StrokeShape = new RoundRectangle { CornerRadius = 16 },
                        Content = datos,
                    },
                    listo,
                },
            },
        };

        var fondo = new Grid();
        var fuera = new BoxView { Color = Colors.Transparent };
        fuera.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await CerrarAsync()) });
        fondo.Add(fuera);
        fondo.Add(new ScrollView { VerticalOptions = LayoutOptions.End, Content = hoja });
        Content = fondo;
    }

    /// <summary>Filas del comprobante; también las usa la pantalla de pago tras confirmar.</summary>
    public static List<View> Datos(Pago pago)
    {
        var filas = new List<View>
        {
            Filas.Dato(Textos.DatoReferencia, Texto(pago.Referencia)),
            Filas.Dato(Textos.DatoFecha, Formato.Fecha(pago.Fecha)),
            Filas.Dato(Textos.PagoComercio, Texto(pago.Comercio)),
            Filas.Dato(Textos.DatoRuc, Texto(pago.Ruc)),
            Filas.Dato(Textos.DatoCuentaOrigen, Texto(pago.CuentaOrigen)),
            Filas.Dato(Textos.DatoImporte, Formato.Importe(pago.Importe, pago.Moneda)),
            Filas.Dato(Textos.DatoMovimiento, Texto(pago.NumeroMovimiento)),
        };
        if (pago.NuevoSaldo is not null)
            filas.Add(Filas.Dato(Textos.DatoNuevoSaldo, Formato.Importe(pago.NuevoSaldo, pago.Moneda)));
        filas.Add(Filas.Dato(Textos.DatoEstado, Texto(pago.Estado)));
        return filas;
    }

    private static string Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? Formato.SinDato : valor;

    protected override bool OnBackButtonPressed()
    {
        _ = CerrarAsync();
        return true;
    }

    private async Task CerrarAsync()
    {
        if (Navigation.ModalStack.Contains(this))
            await Navigation.PopModalAsync();
    }
}
