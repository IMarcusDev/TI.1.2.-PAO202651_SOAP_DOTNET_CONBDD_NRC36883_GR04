using System.Text.Json;

namespace ec.edu.monster.modelos.dto;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Payment requests of "Pagar con QR" kept in the session of a Cliente. Each scan opens one
/// request; its idempotency key is generated the first time the confirmation needs it and is
/// reused for that request until it is paid. A paid request is closed with its receipt reference,
/// so going Back can never render a new key for it. Only the <see cref="Maximo"/> most recent
/// requests are kept. Stored in the session as JSON (Json / Desde).
/// </summary>
public sealed class SolicitudesPagoQr
{
    public const int Maximo = 20;

    // In opening order; open while Referencia is null
    private readonly List<Solicitud> _solicitudes;

    public SolicitudesPagoQr() : this([]) { }

    private SolicitudesPagoQr(List<Solicitud> solicitudes) => _solicitudes = solicitudes;

    /// <summary>Opens a new request and returns its id.</summary>
    public string Abrir()
    {
        string id = Guid.NewGuid().ToString();
        _solicitudes.Add(new Solicitud(id, null, null));
        while (_solicitudes.Count > Maximo)
            _solicitudes.RemoveAt(0);
        return id;
    }

    public bool EstaAbierta(string? id) => Buscar(id) is { Referencia: null };

    /// <summary>Key bound to an open request (generated once, then reused); null when not open.</summary>
    public string? Clave(string? id)
    {
        if (Buscar(id) is not { Referencia: null } solicitud)
            return null;
        if (solicitud.Clave is not null)
            return solicitud.Clave;
        string clave = Guid.NewGuid().ToString();
        Reemplazar(solicitud with { Clave = clave });
        return clave;
    }

    /// <summary>Receipt reference of a closed request; null when open or unknown.</summary>
    public string? Referencia(string? id) => Buscar(id)?.Referencia;

    /// <summary>True only for an open request whose already issued key is exactly this one.</summary>
    public bool AceptaClave(string? id, string? clave)
        => Buscar(id) is { Referencia: null, Clave: not null } solicitud && solicitud.Clave == clave;

    /// <summary>Closes an open request after a successful payment; unknown ids are ignored.</summary>
    public void Cerrar(string? id, string referencia)
    {
        if (Buscar(id) is Solicitud solicitud)
            Reemplazar(solicitud with { Referencia = referencia });
    }

    public string Json() => JsonSerializer.Serialize(_solicitudes);

    /// <summary>The requests saved in the session; an empty set when there are none or they are unreadable.</summary>
    public static SolicitudesPagoQr Desde(string? json)
    {
        if (string.IsNullOrEmpty(json))
            return new SolicitudesPagoQr();
        try
        {
            return new SolicitudesPagoQr(JsonSerializer.Deserialize<List<Solicitud>>(json) ?? []);
        }
        catch (JsonException)
        {
            return new SolicitudesPagoQr();
        }
    }

    private Solicitud? Buscar(string? id) => id is null ? null : _solicitudes.FirstOrDefault(s => s.Id == id);

    private void Reemplazar(Solicitud solicitud)
        => _solicitudes[_solicitudes.FindIndex(s => s.Id == solicitud.Id)] = solicitud;

    public record Solicitud(string Id, string? Clave, string? Referencia);
}
