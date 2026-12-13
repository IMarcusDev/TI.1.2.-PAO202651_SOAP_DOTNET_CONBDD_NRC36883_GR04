namespace MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;

// revisado y aprobado por Marcos Escobar
/// <summary>Moneda que ofrece el servidor para la conversión (listarMonedas).</summary>
public sealed record Moneda(string Codigo, string Nombre)
{
    /// <summary>Texto del selector: «EUR (Euro)».</summary>
    public string Etiqueta => string.IsNullOrWhiteSpace(Nombre) ? Codigo : $"{Codigo} ({Nombre})";

    public override string ToString() => Etiqueta;
}
