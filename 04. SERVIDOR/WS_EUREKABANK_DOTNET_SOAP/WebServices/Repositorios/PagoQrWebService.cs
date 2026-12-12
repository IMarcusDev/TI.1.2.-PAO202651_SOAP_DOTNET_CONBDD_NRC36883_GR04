using WS_EUREKABANK_DOTNET_SOAP.Controllers;
using WS_EUREKABANK_DOTNET_SOAP.Models.Data;
using WS_EUREKABANK_DOTNET_SOAP.Models.DTO;
using WS_EUREKABANK_DOTNET_SOAP.Models.Enums;
using WS_EUREKABANK_DOTNET_SOAP.Services;
using WS_EUREKABANK_DOTNET_SOAP.WS.Interfaces;

namespace WS_EUREKABANK_DOTNET_SOAP.WS.Services
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>Pagos con códigos QR. Nunca lanza al cliente: responde estado y mensaje.</summary>
  public class PagoQrWebService : IPagoQrWebService
  {
    // Solo Empleado. Crea el establecimiento y su QR activo.
    public EstablecimientoResponseDTO RegistrarEstablecimiento(
      string token, string nombre, string ruc, string direccion, string telefono, string correo, string cuentaReceptora
    )
    {
      try
      {
        Establecimiento e = PagoQrController.RegistrarEstablecimiento(
          TokenService.GetSesion(token), nombre, ruc, direccion, telefono, correo, cuentaReceptora
        );
        return new EstablecimientoResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Establecimiento registrado correctamente",
          Establecimiento = EstablecimientoDTO.Desde(e)
        };
      }
      catch (Exception e)
      {
        return new EstablecimientoResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Solo Empleado.
    public ConsultaEstablecimientosResponseDTO ListarEstablecimientos(string token)
    {
      try
      {
        ConsultaEstablecimientosResponseDTO respuesta = new ConsultaEstablecimientosResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de establecimientos exitosa"
        };
        foreach (Establecimiento e in PagoQrController.ListarEstablecimientos(TokenService.GetSesion(token)))
          respuesta.Establecimientos.Add(EstablecimientoDTO.Desde(e));
        return respuesta;
      }
      catch (Exception e)
      {
        return new ConsultaEstablecimientosResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Cualquier sesión. Devuelve solo los datos públicos del comercio.
    public ConsultaQrResponseDTO ConsultarQr(string token, string contenidoQr)
    {
      try
      {
        Establecimiento e = PagoQrController.ConsultarQr(TokenService.GetSesion(token), contenidoQr);
        return new ConsultaQrResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Código QR válido",
          Comercio = ComercioDTO.Desde(e)
        };
      }
      catch (Exception e)
      {
        return new ConsultaQrResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Solo Cliente; paga desde la cuenta de su sesión. La misma claveIdempotencia devuelve el
    // pago original sin debitar otra vez.
    public PagoResponseDTO PagarQr(string token, string contenidoQr, decimal importe, string claveIdempotencia)
    {
      try
      {
        PagoRealizado realizado = PagoQrController.PagarQr(
          TokenService.GetSesion(token), contenidoQr, importe, claveIdempotencia
        );
        return Comprobante(
          realizado,
          realizado.Repetido ? "El pago ya fue registrado anteriormente" : "Pago realizado correctamente"
        );
      }
      catch (Exception e)
      {
        return new PagoResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Cliente: solo sus pagos. Empleado: cualquiera.
    public PagoResponseDTO ConsultarPago(string token, string referencia)
    {
      try
      {
        Pago pago = PagoQrController.ConsultarPago(TokenService.GetSesion(token), referencia);
        return new PagoResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de pago exitosa",
          Pago = PagoDTO.Desde(pago)
        };
      }
      catch (Exception e)
      {
        return new PagoResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Cliente: siempre su cuenta. Empleado: la cuenta indicada o, si está vacía, las últimas de todas.
    public HistorialPagosResponseDTO HistorialPagos(string token, string cuenta)
    {
      try
      {
        HistorialPagosResponseDTO respuesta = new HistorialPagosResponseDTO
        {
          Estado = EstadosEnum.OK,
          Mensaje = "Consulta de pagos exitosa"
        };
        foreach (Pago p in PagoQrController.HistorialPagos(TokenService.GetSesion(token), cuenta))
          respuesta.Pagos.Add(PagoDTO.Desde(p));
        return respuesta;
      }
      catch (Exception e)
      {
        return new HistorialPagosResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    // Solo Empleado. Devuelve el dinero al cliente y deja el pago ANULADO (una sola vez).
    public PagoResponseDTO AnularPago(string token, string referencia, string motivo)
    {
      try
      {
        return Comprobante(
          PagoQrController.AnularPago(TokenService.GetSesion(token), referencia, motivo),
          "Pago anulado correctamente"
        );
      }
      catch (Exception e)
      {
        return new PagoResponseDTO { Estado = EstadosEnum.ERROR, Mensaje = e.Message };
      }
    }

    private static PagoResponseDTO Comprobante(PagoRealizado realizado, string mensaje)
    {
      PagoDTO dto = PagoDTO.Desde(realizado.Pago);
      dto.NuevoSaldo = MovimientoDTO.Monto(realizado.NuevoSaldo);
      return new PagoResponseDTO { Estado = EstadosEnum.OK, Mensaje = mensaje, Pago = dto };
    }
  }
}
