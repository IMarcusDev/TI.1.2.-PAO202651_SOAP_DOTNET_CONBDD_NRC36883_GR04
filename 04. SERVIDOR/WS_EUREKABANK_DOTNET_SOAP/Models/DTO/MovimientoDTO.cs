using System.Globalization;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;

namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  /// <summary>Un movimiento visto desde una cuenta, como lo devuelve consultarMovimientos.</summary>
  //revisado y aprovado por Marcos Escobar
  public class MovimientoDTO
  {
    public int NumeroMovimiento { get; set; }
    public string Fecha { get; set; } = "";
    public string TipoMovimiento { get; set; } = "";
    public string Accion { get; set; } = "";
    public decimal Importe { get; set; }
    public string CuentaReferencia { get; set; } = "";
    // revisado y aprobado por Marcos Escobar
    // Solo en transferencias con conversión (ECUD2, alterno 7). Sin conversión no se envían en SOAP,
    // para que las respuestas de siempre no cambien. MonedaOrigen e ImporteOrigen: lo debitado;
    // MonedaDestino e ImporteConvertido: lo acreditado.
    public string? MonedaOrigen { get; set; }
    public decimal? ImporteOrigen { get; set; }
    public string? MonedaDestino { get; set; }
    public decimal? ImporteConvertido { get; set; }
    public decimal? Tasa { get; set; }
    public string? FechaTasa { get; set; }

    // revisado y aprobado por Marcos Escobar
    // XmlSerializer (SOAP) solo escribe estos campos cuando tienen valor.
    public bool ShouldSerializeTasa() => Tasa != null;
    public bool ShouldSerializeImporteConvertido() => ImporteConvertido != null;
    public bool ShouldSerializeImporteOrigen() => ImporteOrigen != null;

    /// <summary>
    /// La base guarda una transferencia en una sola fila (origen → destino). Para la
    /// cuenta de origen es una SALIDA y para la de destino un INGRESO; la cuenta de
    /// referencia es la otra cuenta. Un depósito es INGRESO y un retiro, SALIDA.
    /// </summary>
    public static MovimientoDTO Desde(Movimiento m, string cuenta)
    {
      MovimientoDTO dto = new MovimientoDTO
      {
        NumeroMovimiento = int.Parse(m.Id),
        Fecha = m.Fecha?.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) ?? "",
        Importe = Monto(m.Valor)
      };

      switch (m.Tipo)
      {
        case "DEPOSITO":
          dto.TipoMovimiento = "Depósito";
          dto.Accion = "INGRESO";
          break;
        case "RETIRO":
          dto.TipoMovimiento = "Retiro";
          dto.Accion = "SALIDA";
          break;
        default:
          bool salida = cuenta == m.CuentaOrigen;
          // revisado y aprobado por Marcos Escobar: los pagos QR y sus anulaciones también son
          // una fila origen → destino y muestran el establecimiento como referencia.
          dto.TipoMovimiento = m.Tipo switch
          {
            "PAGO QR" => "Pago QR",
            "ANULACION QR" => "Anulación pago QR",
            _ => "Transferencia"
          };
          dto.Accion = salida ? "SALIDA" : "INGRESO";
          dto.CuentaReferencia = salida ? m.CuentaDestino : m.CuentaOrigen;
          if (m.Establecimiento != null && (m.Tipo == "PAGO QR" || m.Tipo == "ANULACION QR"))
            dto.CuentaReferencia = m.Establecimiento;
          break;
      }

      // revisado y aprobado por Marcos Escobar
      // El importe va en la moneda de la cuenta consultada: la de destino de una transferencia
      // con conversión ve lo acreditado (IMPORTE_CONVERTIDO); la de origen, lo debitado.
      if (m.Conversion != null)
      {
        if (cuenta == m.CuentaDestino && cuenta != m.CuentaOrigen)
          dto.Importe = m.Conversion.ImporteConvertido;
        dto.MonedaOrigen = m.Conversion.MonedaOrigen;
        dto.ImporteOrigen = m.Conversion.ImporteOrigen;
        dto.MonedaDestino = m.Conversion.MonedaDestino;
        dto.ImporteConvertido = m.Conversion.ImporteConvertido;
        dto.Tasa = m.Conversion.Tasa;
        dto.FechaTasa = ConversionResponseDTO.FechaTasaTexto(m.Conversion.FechaTasa);
      }

      return dto;
    }

    /// <summary>Importe con dos decimales.</summary>
    public static decimal Monto(double valor)
    {
      return Math.Round((decimal)valor, 2, MidpointRounding.AwayFromZero);
    }
  }
}
