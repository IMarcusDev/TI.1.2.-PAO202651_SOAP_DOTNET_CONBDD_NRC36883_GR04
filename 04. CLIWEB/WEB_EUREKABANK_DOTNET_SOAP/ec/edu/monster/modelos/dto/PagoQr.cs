namespace ec.edu.monster.modelos.dto;

// revisado y aprobado por Marcos Escobar
/// <summary>Public data of the merchant behind a QR code, shown before paying: no account, no balance.</summary>
public record Comercio(string Nombre, string Ruc, string Direccion, string ContenidoQr);

// revisado y aprobado por Marcos Escobar
/// <summary>Answer of consultarQr.</summary>
public record ConsultaQr(bool Ok, string Mensaje, Comercio? Comercio, bool SesionExpirada = false)
{
    public static ConsultaQr Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, null, sesionExpirada);
}

// revisado y aprobado por Marcos Escobar
/// <summary>One merchant registered by an employee, with the content of its payment QR (date formatted).</summary>
public record Establecimiento(
    string Nombre,
    string Ruc,
    string Direccion,
    string Telefono,
    string Correo,
    string CuentaReceptora,
    string Estado,
    string EmpleadoRegistro,
    string FechaRegistro,
    string ContenidoQr)
{
    public bool Activo => Estado == "ACTIVO";
}

// revisado y aprobado por Marcos Escobar
/// <summary>Answer of listarEstablecimientos.</summary>
public record ListaEstablecimientos(bool Ok, string Mensaje, IReadOnlyList<Establecimiento> Establecimientos, bool SesionExpirada = false)
{
    public bool SinEstablecimientos => Establecimientos.Count == 0;

    public static ListaEstablecimientos Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, [], sesionExpirada);
}

// revisado y aprobado por Marcos Escobar
/// <summary>Answer of registrarEstablecimiento: the new merchant and its QR.</summary>
public record RegistroEstablecimiento(bool Ok, string Mensaje, Establecimiento? Establecimiento, bool SesionExpirada = false)
{
    public static RegistroEstablecimiento Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, null, sesionExpirada);
}

// revisado y aprobado por Marcos Escobar
/// <summary>
/// One QR payment (receipt or history row): dates as dd/MM/yyyy HH:mm and the movement number with
/// six digits. NuevoSaldo only comes after paying or reversing.
/// </summary>
public record Pago(
    string Referencia,
    string Fecha,
    string Comercio,
    string Ruc,
    string CuentaOrigen,
    decimal? Importe,
    string Moneda,
    string Estado,
    string NumeroMovimiento,
    decimal? NuevoSaldo,
    string AnuladoPor,
    string MotivoAnulacion,
    string FechaAnulacion)
{
    public const string Pagado_ = "PAGADO";
    public const string Anulado_ = "ANULADO";

    /// <summary>Only a PAGADO payment can be reversed by an employee.</summary>
    public bool Pagado => Estado == Pagado_;
    public bool Anulado => Estado == Anulado_;
    public string ImporteFormateado => Formatos.Dinero(Importe);
    public string NuevoSaldoFormateado => Formatos.Dinero(NuevoSaldo);
}

// revisado y aprobado por Marcos Escobar
/// <summary>Answer of pagarQr, consultarPago and anularPago: one payment.</summary>
public record ResultadoPago(bool Ok, string Mensaje, Pago? Pago, bool SesionExpirada = false)
{
    public static ResultadoPago Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, null, sesionExpirada);
}

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Answer of historialPagos, newest first like HistorialCuenta: the movement number is the server's
/// global ID, so the largest one is the newest; numbers that cannot be read go last, in reverse
/// arrival order.
/// </summary>
public record HistorialPagos(bool Ok, string Mensaje, IReadOnlyList<Pago> Pagos, bool SesionExpirada = false)
{
    public bool SinPagos => Pagos.Count == 0;

    public static HistorialPagos Error(string mensaje, bool sesionExpirada = false) => new(false, mensaje, [], sesionExpirada);

    public static IReadOnlyList<Pago> RecientesPrimero(IEnumerable<Pago> pagos)
        => pagos.Reverse()
            .Select((pago, orden) => (pago, orden))
            .OrderByDescending(p => long.TryParse(p.pago.NumeroMovimiento.Trim(), out long n) ? n : long.MinValue)
            .ThenBy(p => p.orden)
            .Select(p => p.pago)
            .ToList();
}
