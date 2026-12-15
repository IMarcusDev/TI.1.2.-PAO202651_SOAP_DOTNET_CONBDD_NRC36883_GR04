namespace MOV_EUREKABANK_DOTNET_SOAP.Config;

public static class SoapConfig
{
    /// <summary>
    /// Servidor SOAP de EurekaBank (WS_EUREKABANK_DOTNET_SOAP, perfil http de launchSettings).
    /// 10.0.2.2 es el equipo anfitrión visto desde el emulador; en un celular físico use la IP del servidor.
    /// </summary>
    public const string UrlBase = "http://172.17.225.150:5171/";

    /// <summary>Namespace que publica SoapCore para un [ServiceContract] sin Namespace.</summary>
    public const string Namespace = "http://tempuri.org/";

    public const string ServicioLogin = "LoginWebService.svc";
    public const string ServicioMovimiento = "MovimientoWebService.svc";

    /// <summary>Nombre de las interfaces [ServiceContract]; forman la SOAPAction (Namespace + Contrato + "/" + operación).</summary>
    public const string ContratoLogin = "ILoginWebService";
    public const string ContratoMovimiento = "IMovimientoWebService";

    // revisado y aprobado por Marcos Escobar: servicios del mashup
    public const string ServicioAgencia = "AgenciaWebService.svc";
    public const string ServicioConversion = "ConversionWebService.svc";
    public const string ServicioPagoQr = "PagoQrWebService.svc";
    public const string ContratoAgencia = "IAgenciaWebService";
    public const string ContratoConversion = "IConversionWebService";
    public const string ContratoPagoQr = "IPagoQrWebService";

    /// <summary>User-Agent propio para las teselas de OpenStreetMap y OSRM (política de uso de OSM).</summary>
    public const string AgenteUsuario = "EurekaBank-Movil/1.0 (ESPE NRC36883)";

    /// <summary>RNF-007: el cliente deja de esperar a los 15 segundos.</summary>
    public const int TiempoEsperaSegundos = 15;
    public static readonly TimeSpan TiempoEspera = TimeSpan.FromSeconds(TiempoEsperaSegundos);
}
