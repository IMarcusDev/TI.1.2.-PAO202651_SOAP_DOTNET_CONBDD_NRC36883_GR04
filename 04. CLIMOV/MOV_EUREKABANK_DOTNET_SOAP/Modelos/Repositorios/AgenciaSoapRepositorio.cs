using MOV_EUREKABANK_DOTNET_SOAP.Config;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Soap;

namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Repositorios;

// revisado y aprobado por Marcos Escobar
/// <summary>AgenciaWebService (listarAgenciasActivas, sin token). La administración es solo del web.</summary>
public class AgenciaSoapRepositorio(string urlBase, SoapTransporte transporte, IVerificadorRed red)
    : RepositorioSoap(urlBase, SoapConfig.ServicioAgencia, SoapConfig.ContratoAgencia, transporte, red), IAgenciaRepositorio
{
    public const string NoSePudieronListar = "No se pudieron consultar las agencias";

    public Task<Resultado<IReadOnlyList<Agencia>>> ListarAgenciasActivasAsync()
        => InvocarAsync<IReadOnlyList<Agencia>>(Peticion("listarAgenciasActivas"), NoSePudieronListar,
            r => r.Registros("codigo").Select(a => new Agencia(
                Valor(a, "codigo"), Valor(a, "nombre"), Valor(a, "direccion"), Valor(a, "ciudad"),
                Valor(a, "provincia"), Valor(a, "telefono"), Valor(a, "correo"), Valor(a, "horario"),
                Valor(a, "servicios"), Decimal(Valor(a, "latitud")), Decimal(Valor(a, "longitud")))).ToList());
}
