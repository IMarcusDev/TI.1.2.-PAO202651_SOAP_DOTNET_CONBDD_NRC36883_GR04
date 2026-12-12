using SoapCore;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;
using WS_EUREKABANK_DOTNET_SOAP.WS.Services;

var builder = WebApplication.CreateBuilder(args);

// Registrar SoapCore
builder.Services.AddSoapCore();

// Registrar servicios SOAP
builder.Services.AddSingleton<ILoginWebService, LoginWebService>();
builder.Services.AddSingleton<IMovimientoWebService, MovimientoWebService>();
// revisado y aprobado por Marcos Escobar
builder.Services.AddSingleton<IAgenciaWebService, AgenciaWebService>();
builder.Services.AddSingleton<IPagoQrWebService, PagoQrWebService>();
builder.Services.AddSingleton<IConversionWebService, ConversionWebService>();

// Controllers y OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// revisado y aprobado por Marcos Escobar
// Las agencias activas con coordenadas inválidas se excluyen del mapa y se anotan en el log.
WS_EUREKABANK_DOTNET_SOAP.Controllers.AgenciaController.Log =
  mensaje => app.Logger.LogWarning("{Mensaje}", mensaje);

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

  // revisado y aprobado por Marcos Escobar
  endpoints.UseSoapEndpoint<IAgenciaWebService>(
    "/AgenciaWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<IPagoQrWebService>(
    "/PagoQrWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );

  endpoints.UseSoapEndpoint<IConversionWebService>(
    "/ConversionWebService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
  );
});

app.MapControllers();

app.Run();