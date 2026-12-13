namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Agencia con su distancia en línea recta al origen; null si no se conoce la ubicación.</summary>
public sealed record AgenciaUbicada(Agencia Agencia, double? DistanciaKm);
