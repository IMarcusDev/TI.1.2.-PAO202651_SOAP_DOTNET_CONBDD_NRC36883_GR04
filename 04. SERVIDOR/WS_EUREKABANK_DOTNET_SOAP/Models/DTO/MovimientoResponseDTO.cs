namespace WS_EUREKABANK_DOTNET_SOAP.Models.DTO
{
  public class MovimientoResponseDTO : ResponseDTO
  {
    public int IdMovimiento { get; set; }
    //revisado y aprovado por Marcos Escobar
    public int NumeroMovimiento { get; set; }
    //revisado y aprovado por Marcos Escobar
    public decimal? NuevoSaldo { get; set; }
    // revisado y aprobado por Marcos Escobar
    // registrarTransferencia (ECUD3, alterno 11): Conversion es true/false; las monedas, la tasa,
    // su fecha y el importe acreditado solo van si hubo conversión. Si son nulos no se envían en
    // SOAP (depósitos, retiros y operaciones heredadas).
    public bool? Conversion { get; set; }
    public string? MonedaOrigen { get; set; }
    public string? MonedaDestino { get; set; }
    public decimal? Tasa { get; set; }
    public decimal? ImporteConvertido { get; set; }
    public string? FechaTasa { get; set; }

    // revisado y aprobado por Marcos Escobar
    // XmlSerializer (SOAP) solo escribe estos campos cuando tienen valor.
    public bool ShouldSerializeTasa() => Tasa != null;
    public bool ShouldSerializeImporteConvertido() => ImporteConvertido != null;
    public bool ShouldSerializeConversion() => Conversion != null;

    // revisado y aprobado por Marcos Escobar
    /// <summary>
    /// Respuesta de un registro exitoso. La transferencia siempre dice si hubo conversión; las
    /// monedas, la tasa y el equivalente solo van si la hubo.
    /// </summary>
    public static MovimientoResponseDTO Desde(Data.Movimiento movimiento, string mensajeOk)
    {
      int numero = int.Parse(movimiento.Id);
      MovimientoResponseDTO respuesta = new MovimientoResponseDTO
      {
        Estado = Enums.EstadosEnum.OK,
        Mensaje = mensajeOk,
        IdMovimiento = numero,
        NumeroMovimiento = numero,
        NuevoSaldo = MovimientoDTO.Monto(movimiento.NuevoSaldo)
      };
      if (movimiento.Tipo == "TRANSFERENCIA")
        respuesta.Conversion = movimiento.Conversion != null;
      if (movimiento.Conversion != null)
      {
        respuesta.MonedaOrigen = movimiento.Conversion.MonedaOrigen;
        respuesta.MonedaDestino = movimiento.Conversion.MonedaDestino;
        respuesta.Tasa = movimiento.Conversion.Tasa;
        respuesta.ImporteConvertido = movimiento.Conversion.ImporteConvertido;
        respuesta.FechaTasa = ConversionResponseDTO.FechaTasaTexto(movimiento.Conversion.FechaTasa);
      }
      return respuesta;
    }
  }
}
