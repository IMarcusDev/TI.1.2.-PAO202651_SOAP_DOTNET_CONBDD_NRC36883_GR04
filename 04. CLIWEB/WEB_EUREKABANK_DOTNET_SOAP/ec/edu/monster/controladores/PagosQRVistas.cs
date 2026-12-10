using ec.edu.monster.modelos.dto;

namespace ec.edu.monster.controladores;

/// <summary>Model of the "Pagos QR" home: the employee's form, or the customer's payment and history.</summary>
public class PagosQRVistaInicio
{
    public bool EsEmpleado { get; init; }
    public bool SoloEmpleados { get; init; }
    public List<EstablecimientoQR> Establecimientos { get; init; } = [];
    public List<PagoQRHistorial> Pagos { get; init; } = [];
    public string CuentaConsultada { get; init; } = "";
    public string? ErrorHistorial { get; init; }
    public string? Error { get; init; }
    public string? ImporteIngresado { get; init; }
    public int? EstablecimientoElegido { get; init; }
}

/// <summary>Model of the QR the employee shows to the customer.</summary>
public class PagosQRVistaCobro
{
    public string Token { get; init; } = "";
    public string Enlace { get; init; } = "";
    public string QrDataUri { get; init; } = "";
    public string Comercio { get; init; } = "";
    public decimal Importe { get; init; }
    public DateTime FechaExpiracion { get; init; }
    public bool Vigente { get; init; }
}

/// <summary>Model of the payment screen: what the customer is about to pay and the confirmation form.</summary>
public class PagosQRVistaResolver
{
    public string Token { get; init; } = "";
    public string Comercio { get; init; } = "";
    public decimal Importe { get; init; }
    public DateTime FechaExpiracion { get; init; }
    public string EstadoSolicitud { get; init; } = "";
    public bool PuedePagar { get; init; }
    public string CuentaOrigen { get; init; } = "";
    public string? Error { get; init; }
}

/// <summary>Receipt of a confirmed payment, read from the flash.</summary>
public class PagosQRVistaComprobante
{
    public Dictionary<string, string> Recibo { get; init; } = new();
}
