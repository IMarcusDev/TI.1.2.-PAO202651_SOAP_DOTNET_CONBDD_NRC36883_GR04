using MOV_EUREKABANK_DOTNET_SOAP.Config;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Soap;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Repositorios;

// revisado y aprobado por Marcos Escobar
/// <summary>ConversionWebService: listarMonedas (sin token) y convertirMonto (solo calcula).</summary>
public class ConversionSoapRepositorio(string urlBase, SoapTransporte transporte, IVerificadorRed red)
    : RepositorioSoap(urlBase, SoapConfig.ServicioConversion, SoapConfig.ContratoConversion, transporte, red), IConversionRepositorio
{
    public const string NoSePudieronListar = "No se pudieron consultar las monedas";
    public const string NoSePudoConvertir = "No fue posible obtener el tipo de cambio, intente más tarde";

    public Task<Resultado<IReadOnlyList<Moneda>>> ListarMonedasAsync()
        => InvocarAsync<IReadOnlyList<Moneda>>(Peticion("listarMonedas"), NoSePudieronListar,
            r => r.Registros("codigo").Select(m => new Moneda(Valor(m, "codigo"), Valor(m, "nombre"))).ToList());

    public Task<Resultado<Conversion>> ConvertirMontoAsync(string token, string cuenta, decimal importe, string monedaDestino)
        => InvocarAsync(Peticion("convertirMonto")
                .Parametro("token", token)
                .Parametro("cuenta", cuenta)
                .Parametro("importe", importe)
                .Parametro("monedaDestino", monedaDestino),
            NoSePudoConvertir,
            r => new Conversion(cuenta,
                Decimal(r.Texto("importe")) ?? importe,
                TextoOVacio(r.Texto("monedaOrigen")),
                TextoOVacio(r.Texto("monedaDestino")),
                Decimal(r.Texto("tasa")),
                Decimal(r.Texto("importeConvertido")),
                TextoOVacio(r.Texto("fechaTasa")),
                Decimal(r.Texto("saldoRestante")),
                TextoOVacio(r.Texto("proveedor"))));
}
