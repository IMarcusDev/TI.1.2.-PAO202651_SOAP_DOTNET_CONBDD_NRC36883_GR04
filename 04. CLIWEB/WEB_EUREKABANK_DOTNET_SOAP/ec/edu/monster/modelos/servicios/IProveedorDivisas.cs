namespace ec.edu.monster.modelos.servicios;

/// <summary>
/// Cotizaciones de monedas de una API externa (RF12). Solo informa: nunca cambia saldos.
/// Devuelve null cuando no hay cotización (API caída, moneda no soportada o respuesta inválida);
/// quien llama decide el mensaje para el usuario.
/// </summary>
public interface IProveedorDivisas
{
    /// <summary>Cuántas unidades de "hacia" vale una unidad de "desde". Null si no hay cotización.</summary>
    Task<decimal?> TasaAsync(string desde, string hacia);
}
