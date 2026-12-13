using Microsoft.Maui.Controls.Shapes;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD13 paso 2: lector de códigos QR con la cámara (ZXing.Net.Maui). Devuelve el primer contenido leído o
/// null si el usuario vuelve atrás. El permiso de cámara se pide antes de abrirla.
/// </summary>
public class EscanerQrPage : ContentPage
{
    private readonly TaskCompletionSource<string?> _resultado = new();
    private readonly CameraBarcodeReaderView _lector;

    private EscanerQrPage()
    {
        BackgroundColor = Colors.Black;
        Shell.SetPresentationMode(this, PresentationMode.ModalAnimated);

        _lector = new CameraBarcodeReaderView
        {
            Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode, AutoRotate = true, Multiple = false },
            IsDetecting = true,
        };
        _lector.BarcodesDetected += (_, e) =>
        {
            string? valor = e.Results?.FirstOrDefault(r => !string.IsNullOrWhiteSpace(r.Value))?.Value;
            if (valor is not null)
                MainThread.BeginInvokeOnMainThread(async () => await TerminarAsync(valor));
        };

        var marco = new Border
        {
            WidthRequest = 240,
            HeightRequest = 240,
            Stroke = Colors.White,
            StrokeThickness = 3,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
        };
        var indicacion = new Label
        {
            Text = Textos.EscanearIndicacion,
            TextColor = Colors.White,
            FontSize = 16,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(24, 0, 24, 0),
            VerticalOptions = LayoutOptions.Center,
            TranslationY = 170,
        };
        var cancelar = new Button
        {
            Text = Textos.Cancelar,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#66000000"),
            BorderColor = Colors.White,
            BorderWidth = 1,
            CornerRadius = 22,
            HeightRequest = 44,
            Padding = new Thickness(24, 0),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0, 0, 0, 48),
        };
        cancelar.Clicked += async (_, _) => await TerminarAsync(null);
        var titulo = new Label
        {
            Text = Textos.EscanearQr,
            TextColor = Colors.White,
            FontSize = 20,
            FontFamily = "OpenSansSemibold",
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 48, 0, 0),
        };

        Content = new Grid { Children = { _lector, marco, indicacion, titulo, cancelar } };
    }

    /// <summary>Pide el permiso de cámara, abre el lector y espera el contenido del QR (null si se cancela).</summary>
    public static async Task<string?> EscanearAsync(Page origen)
    {
        PermissionStatus estado = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (estado != PermissionStatus.Granted)
            estado = await Permissions.RequestAsync<Permissions.Camera>();
        if (estado != PermissionStatus.Granted)
        {
            await origen.DisplayAlertAsync(Textos.EscanearQr, Textos.PermisoCamaraNegado, Textos.Aceptar);
            return null;
        }

        var pagina = new EscanerQrPage();
        await origen.Navigation.PushModalAsync(pagina);
        return await pagina._resultado.Task;
    }

    protected override bool OnBackButtonPressed()
    {
        _ = TerminarAsync(null);
        return true;
    }

    private async Task TerminarAsync(string? valor)
    {
        if (_resultado.Task.IsCompleted)
            return;
        _lector.IsDetecting = false;
        _resultado.TrySetResult(valor);
        if (Navigation.ModalStack.Contains(this))
            await Navigation.PopModalAsync();
    }
}
