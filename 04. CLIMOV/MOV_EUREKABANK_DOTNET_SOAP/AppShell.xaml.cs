namespace MOV_EUREKABANK_DOTNET_SOAP
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // revisado y aprobado por Marcos Escobar: pantallas del mashup que se abren desde Servicios o el login
            Routing.RegisterRoute(Vista.ServiciosPage.Rutas.Conversion, typeof(Vista.ConversionPage));
            Routing.RegisterRoute(Vista.ServiciosPage.Rutas.PagoQr, typeof(Vista.PagoQrPage));
            Routing.RegisterRoute(Vista.ServiciosPage.Rutas.HistorialPagos, typeof(Vista.HistorialPagosPage));
            Routing.RegisterRoute(Vista.ServiciosPage.Rutas.Agencias, typeof(Vista.AgenciasPage));
        }
    }
}
