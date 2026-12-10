namespace ec.edu.monster.modelos.dto;

/// <summary>Result of a call to the SOAP PagoQRWebService: success, the server message and the data.</summary>
public record PagoQRResultado<T>(bool Ok, string Mensaje, bool SesionExpirada, T? Datos)
{
    public static PagoQRResultado<T> Error(string mensaje, bool sesionExpirada = false)
        => new(false, mensaje, sesionExpirada, default);
}

public record EstablecimientoQR(int Id, string Nombre, bool Activo);

/// <summary>A payment request: the data a customer sees before paying (no account data).</summary>
public record SolicitudQR(
    string Token,
    int IdEstablecimiento,
    string Comercio,
    decimal Importe,
    DateTime FechaExpiracion,
    string Estado,
    bool Vigente);

/// <summary>Receipt of a confirmed QR payment.</summary>
public record ComprobanteQR(
    int IdPago,
    string Referencia,
    string Comercio,
    decimal Importe,
    string CuentaOrigen,
    DateTime FechaPago,
    decimal NuevoSaldo);

public record PagoQRHistorial(int IdPago, string Referencia, string Comercio, decimal Importe, DateTime FechaPago, string Estado);
