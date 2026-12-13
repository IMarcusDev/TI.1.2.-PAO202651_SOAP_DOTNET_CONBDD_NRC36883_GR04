namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Ruta de OSRM: distancia (m), duración (s), puntos (latitud, longitud) e indicaciones.</summary>
public sealed record Ruta(double DistanciaM, double DuracionS, IReadOnlyList<(double Latitud, double Longitud)> Puntos,
                          IReadOnlyList<string> Pasos);
