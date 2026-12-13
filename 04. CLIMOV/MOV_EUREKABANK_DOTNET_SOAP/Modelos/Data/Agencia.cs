namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Agencia activa (Agencia/listarAgenciasActivas, ECUD7).</summary>
public sealed record Agencia(string Codigo, string Nombre, string Direccion, string Ciudad, string Provincia,
                             string Telefono, string Correo, string Horario, string Servicios,
                             decimal? Latitud, decimal? Longitud);
