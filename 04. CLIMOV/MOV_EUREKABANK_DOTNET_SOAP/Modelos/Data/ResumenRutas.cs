namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>ECUD8: hasta tres rutas, con el índice de la recomendada (más rápida) y el de la más corta.</summary>
public sealed record ResumenRutas(IReadOnlyList<Ruta> Rutas, int Recomendada, int MasCorta);
