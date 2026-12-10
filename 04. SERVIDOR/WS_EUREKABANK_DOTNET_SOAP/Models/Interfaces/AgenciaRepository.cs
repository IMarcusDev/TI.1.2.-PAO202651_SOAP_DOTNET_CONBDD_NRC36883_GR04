using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces
{
  public abstract class AgenciaRepository
  {
    public abstract List<Agencia> ConsultarAgencias();
  }
}
