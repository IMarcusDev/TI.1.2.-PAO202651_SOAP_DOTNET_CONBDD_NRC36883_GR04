using SoapCore;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Models.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.Models.Repositories;
using WS_EUREKABANK_DOTNET_SOAP.WS.Services;

var builder = WebApplication.CreateBuilder(args);

// Registrar SoapCore
builder.Services.AddSoapCore();

// Registrar servicios SOAP
builder.Services.AddSingleton<ILoginWebService, LoginWebService>();
builder.Services.AddSingleton<IMovimientoWebService, MovimientoWebService>();

// Agencias (RF09): nuevo servicio SOAP y su repositorio
builder.Services.AddSingleton<AgenciaRepository, AgenciaImplRepository>();
builder.Services.AddSingleton<IAgenciaWebService, AgenciaWebService>();

// Pagos QR (Parte Práctica Dos): nuevo servicio SOAP; el controlador usa su propio repositorio
builder.Services.AddSingleton<IPagoQRWebService, PagoQRWebService>();

// Cuentas del cliente autenticado (RF04/RF05)
builder.Services.AddSingleton<ICuentaWebService, CuentaWebService>();

// Clientes: alta y listado, solo para el empleado (RF02/RF03)
builder.Services.AddSingleton<ClienteRepository, ClienteImplRepository>();
builder.Services.AddSingleton<IClienteWebService, ClienteWebService>();

// Controllers y OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configuración del pipeline
if (app.Environment.IsDevelopment())
{
  app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

// Endpoints SOAP
app.UseRouting();

app.UseEndpoints(endpoints =>
{
  endpoints.UseSoapEndpoint<ILoginWebService>(
    "/LoginWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<IMovimientoWebService>(
    "/MovimientoWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<IAgenciaWebService>(
    "/AgenciaWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<IPagoQRWebService>(
    "/PagoQRWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<ICuentaWebService>(
    "/CuentaWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<IClienteWebService>(
    "/ClienteWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );
});

app.MapControllers();

app.Run();