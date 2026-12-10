using ec.edu.monster.modelos.servicios;

namespace ec.edu.monster.fakes;

/// <summary>Cotizaciones de mentira: responde una tasa fija o simula que la API no responde.</summary>
public class FakeProveedorDivisas : IProveedorDivisas
{
    private decimal? _tasa;
    private bool _falla;

    public List<(string Desde, string Hacia)> Consultas { get; } = [];

    public void Responder(decimal tasa)
    {
        _tasa = tasa;
        _falla = false;
    }

    public void Fallar() => _falla = true;

    public Task<decimal?> TasaAsync(string desde, string hacia)
    {
        Consultas.Add((desde, hacia));
        return Task.FromResult(_falla ? null : _tasa);
    }
}
