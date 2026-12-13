namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Datos del comercio que devuelve consultarQr antes de pedir el importe.</summary>
public sealed record Comercio(string Nombre, string Ruc, string Direccion, string ContenidoQr);
