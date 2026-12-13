using Microsoft.Extensions.Logging;
using MOV_EUREKABANK_DOTNET_SOAP.Config;
using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Integracion;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Repositorios;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Soap;
using MOV_EUREKABANK_DOTNET_SOAP.Servicios;
using MOV_EUREKABANK_DOTNET_SOAP.Vista;
using SkiaSharp.Views.Maui.Controls.Hosting;
using ZXing.Net.Maui.Controls;

namespace MOV_EUREKABANK_DOTNET_SOAP
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                // revisado y aprobado por Marcos Escobar: Mapsui dibuja con SkiaSharp; ZXing lee el QR con la cámara
                .UseSkiaSharp()
                .UseBarcodeReader()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Modelo: la sesión y los repositorios SOAP viven mientras dura la app.
            builder.Services.AddSingleton<SesionServicio>();
            builder.Services.AddSingleton<IVerificadorRed, RedMaui>();
            builder.Services.AddSingleton<SoapTransporte>();
            builder.Services.AddSingleton<ILoginRepositorio>(s =>
                new LoginSoapRepositorio(SoapConfig.UrlBase, s.GetRequiredService<SoapTransporte>(), s.GetRequiredService<IVerificadorRed>()));
            builder.Services.AddSingleton<IMovimientoRepositorio>(s =>
                new MovimientoSoapRepositorio(SoapConfig.UrlBase, s.GetRequiredService<SoapTransporte>(), s.GetRequiredService<IVerificadorRed>()));

            // revisado y aprobado por Marcos Escobar: mashup (conversión, pagos QR y agencias con rutas de OSRM)
            builder.Services.AddSingleton<IConversionRepositorio>(s =>
                new ConversionSoapRepositorio(SoapConfig.UrlBase, s.GetRequiredService<SoapTransporte>(), s.GetRequiredService<IVerificadorRed>()));
            builder.Services.AddSingleton<IAgenciaRepositorio>(s =>
                new AgenciaSoapRepositorio(SoapConfig.UrlBase, s.GetRequiredService<SoapTransporte>(), s.GetRequiredService<IVerificadorRed>()));
            builder.Services.AddSingleton<IPagoQrRepositorio>(s =>
                new PagoQrSoapRepositorio(SoapConfig.UrlBase, s.GetRequiredService<SoapTransporte>(), s.GetRequiredService<IVerificadorRed>()));
            builder.Services.AddSingleton<IProveedorRutas>(_ => new OsrmProveedor(OsrmProveedor.CrearCliente(SoapConfig.AgenteUsuario)));

            // Controladores y vistas
            builder.Services.AddTransient<LoginControlador>();
            builder.Services.AddTransient<MovimientosControlador>();
            builder.Services.AddTransient<OperacionControlador>(s => new OperacionControlador(
                s.GetRequiredService<IMovimientoRepositorio>(), s.GetRequiredService<IConversionRepositorio>(), s.GetRequiredService<SesionServicio>()));
            builder.Services.AddTransient<ConversionControlador>();
            builder.Services.AddTransient<AgenciaControlador>();
            builder.Services.AddTransient<PagosControlador>();
            // Una sola solicitud de pago abierta por sesión de la app: el reintento reutiliza su clave.
            builder.Services.AddSingleton<PagoQrControlador>(s => new PagoQrControlador(
                s.GetRequiredService<IPagoQrRepositorio>(), s.GetRequiredService<SesionServicio>()));

            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<InicioPage>();
            builder.Services.AddTransient<MovimientosPage>();
            builder.Services.AddTransient<OperacionesPage>();
            builder.Services.AddTransient<ServiciosPage>();
            builder.Services.AddTransient<ConversionPage>();
            builder.Services.AddTransient<PagoQrPage>();
            builder.Services.AddTransient<HistorialPagosPage>();
            builder.Services.AddTransient<AgenciasPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Sin la línea inferior que Android dibuja en los Entry: el contorno lo pone CampoTexto.
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SinSubrayado", (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
            });
            // revisado y aprobado por Marcos Escobar: lo mismo para la lista desplegable de CampoSelector
            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("SinSubrayado", (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
            });

            return builder.Build();
        }
    }
}
