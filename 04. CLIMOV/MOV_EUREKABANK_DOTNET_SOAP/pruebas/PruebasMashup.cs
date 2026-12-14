using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Enums;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Interfaces;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Repositorios;
using MOV_EUREKABANK_DOTNET_SOAP.Servicios;
using MOV_EUREKABANK_DOTNET_SOAP.Utils;

namespace MOV_EUREKABANK_DOTNET_SOAP.Pruebas;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Conversión (ECUD10), transferencia con conversión (ECUD3 alterno 11) y pago con QR con transporte simulado:
/// nunca se llama a Frankfurter ni al servidor real. Respuestas como las publica SoapCore (PascalCase).
/// </summary>
public static class PruebasMashup
{
    private const string UrlBase = "http://servidor:5171/";
    private const string Ns = "http://tempuri.org/";
    private const string Qr = "EUREKABANK|PAY|a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0";

    private static SesionServicio Sesion(Perfil perfil)
    {
        var sesion = new SesionServicio();
        sesion.Iniciar(new Sesion("tok", perfil, "Usuario", perfil == Perfil.Cliente ? "00100001" : null));
        return sesion;
    }

    private static TransporteFalso Ok(string operacion, string contenido)
        => TransporteFalso.Responde(TransporteFalso.Respuesta(operacion, "<Estado>OK</Estado>" + contenido));

    private static ConversionSoapRepositorio Conversion(TransporteFalso t) => new(UrlBase, t, new RedFalsa(false));

    private static PagoQrSoapRepositorio PagosQr(TransporteFalso t) => new(UrlBase, t, new RedFalsa(false));

    private static MovimientoSoapRepositorio Movimientos(TransporteFalso t) => new(UrlBase, t, new RedFalsa(false));

    /// <summary>Repositorio de pagos en memoria: recuerda las claves de idempotencia y responde lo indicado.</summary>
    private sealed class PagosFalsos : IPagoQrRepositorio
    {
        public List<string> Claves { get; } = [];
        public Resultado<Pago>? RespuestaPago { get; set; }

        public Task<Resultado<Comercio>> ConsultarQrAsync(string token, string contenidoQr)
            => Task.FromResult(Resultado<Comercio>.Ok(new Comercio("Tienda Sol", "1790000000001", "Calle 1", contenidoQr), "Código QR válido"));

        public Task<Resultado<Pago>> PagarQrAsync(string token, string contenidoQr, decimal importe, string claveIdempotencia)
        {
            Claves.Add(claveIdempotencia);
            return Task.FromResult(RespuestaPago ?? Resultado<Pago>.Ok(
                new Pago("PQ-1", "2026-12-12T10:00:00", "Tienda Sol", "1790000000001", "00100001", importe, "USD",
                         Pago.EstadoPagado, "15", 444.85m), "Pago realizado correctamente"));
        }

        public Task<Resultado<IReadOnlyList<Pago>>> HistorialPagosAsync(string token, string cuenta)
            => Task.FromResult(Resultado<IReadOnlyList<Pago>>.Ok([], "ok"));
    }

    public static Ejecutor Crear()
    {
        var e = new Ejecutor();

        // ---------- Conversión ----------
        e.Caso("ConversionWebService/listarMonedas: códigos y nombres, sin token", async () =>
        {
            var t = Ok("listarMonedas", "<Mensaje>Consulta de monedas exitosa</Mensaje><Monedas>"
                + "<MonedaDTO><Codigo>EUR</Codigo><Nombre>Euro</Nombre></MonedaDTO>"
                + "<MonedaDTO><Codigo>JPY</Codigo><Nombre>Yen japonés</Nombre></MonedaDTO></Monedas>");

            Resultado<IReadOnlyList<Moneda>> r = await Conversion(t).ListarMonedasAsync();

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual(2, r.Datos!.Count);
            Afirmar.Igual("JPY (Yen japonés)", r.Datos[1].Etiqueta);
            Afirmar.Igual(UrlBase + "ConversionWebService.svc", t.Ultima.Url);
            Afirmar.Igual(Ns + "IConversionWebService/listarMonedas", t.Ultima.Accion);
            Afirmar.Contiene("<listarMonedas xmlns=\"http://tempuri.org/\"></listarMonedas>", t.Ultima.Sobre);
        });
        e.Caso("ConversionWebService/convertirMonto: parámetros y lectura del resultado", async () =>
        {
            var t = Ok("convertirMonto", "<Mensaje>Conversión realizada correctamente</Mensaje><Importe>20.00</Importe>"
                + "<MonedaOrigen>USD</MonedaOrigen><MonedaDestino>EUR</MonedaDestino><Tasa>0.92404</Tasa>"
                + "<ImporteConvertido>18.48</ImporteConvertido><FechaTasa>2026-12-12</FechaTasa>"
                + "<SaldoRestante>480.00</SaldoRestante><Proveedor>Frankfurter</Proveedor>");

            Resultado<Conversion> r = await Conversion(t).ConvertirMontoAsync("tok", "00100001", 20m, "EUR");

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual(18.48m, r.Datos!.ImporteConvertido);
            Afirmar.Igual(0.92404m, r.Datos.Tasa);
            Afirmar.Igual(480.00m, r.Datos.SaldoRestante);
            Afirmar.Igual("Frankfurter", r.Datos.Proveedor);
            Afirmar.Igual("EUR", r.Datos.Equivalente()!.Moneda);
            Afirmar.Igual(Ns + "IConversionWebService/convertirMonto", t.Ultima.Accion);
            Afirmar.Contiene("<token>tok</token><cuenta>00100001</cuenta><importe>20.00</importe><monedaDestino>EUR</monedaDestino>",
                             t.Ultima.Sobre);
        });
        e.Caso("Sin tasa se muestra el mensaje del servidor; el token inválido cierra la sesión", async () =>
        {
            var sinTasa = TransporteFalso.Responde(TransporteFalso.Respuesta("convertirMonto",
                "<Estado>ERROR</Estado><Mensaje>No fue posible obtener el tipo de cambio, intente más tarde</Mensaje>"));
            var token = TransporteFalso.Responde(TransporteFalso.Respuesta("convertirMonto",
                "<Estado>ERROR</Estado><Mensaje>Token inválido o sesión expirada</Mensaje>"));

            Afirmar.Igual("No fue posible obtener el tipo de cambio, intente más tarde",
                          (await Conversion(sinTasa).ConvertirMontoAsync("tok", "00100001", 10m, "EUR")).Mensaje);
            Afirmar.Verdadero((await Conversion(token).ConvertirMontoAsync("viejo", "00100001", 10m, "EUR")).SesionExpirada, "sesión expirada");
        });
        e.Caso("ConversionControlador: valida cuenta (empleado), importe y moneda en ese orden", () =>
        {
            var empleado = new ConversionControlador(Conversion(Ok("x", "")), Sesion(Perfil.Empleado));
            var cliente = new ConversionControlador(Conversion(Ok("x", "")), Sesion(Perfil.Cliente));

            Afirmar.Igual(Campo.Cuenta, empleado.Validar("12", "", "").Campo);
            Afirmar.Igual(Campo.Importe, cliente.Validar("", "0", "EUR").Campo);
            Afirmar.Igual(ConversionControlador.MonedaVacia, cliente.Validar("", "10", " ").Mensaje);
            Afirmar.Verdadero(cliente.Validar("", "10", "EUR (Euro)").Valido, "válido");
            Afirmar.Igual("EUR", ConversionControlador.CodigoMoneda("eur (Euro)"));
        });
        e.Caso("ConversionControlador: el cliente convierte desde la cuenta de su sesión", async () =>
        {
            var t = Ok("convertirMonto", "<Mensaje>ok</Mensaje><ImporteConvertido>9.24</ImporteConvertido><MonedaDestino>EUR</MonedaDestino><Tasa>0.924</Tasa>");
            var controlador = new ConversionControlador(Conversion(t), Sesion(Perfil.Cliente));

            Resultado<Conversion> r = await controlador.ConvertirAsync("99999999", "10", "EUR (Euro)");

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Contiene("<cuenta>00100001</cuenta>", t.Ultima.Sobre);
            Afirmar.Contiene("<monedaDestino>EUR</monedaDestino>", t.Ultima.Sobre);
        });

        // ---------- Transferencia entre cuentas de distinta moneda (revisado y aprobado por Marcos Escobar) ----------
        e.Caso("MovimientoWebService/registrarTransferencia entre monedas: lo acreditado y la moneda de origen en el comprobante", async () =>
        {
            var t = Ok("registrarTransferencia", "<Mensaje>Transferencia registrada correctamente</Mensaje>"
                + "<NumeroMovimiento>9</NumeroMovimiento><NuevoSaldo>480.00</NuevoSaldo><Conversion>true</Conversion>"
                + "<MonedaOrigen>USD</MonedaOrigen><MonedaDestino>EUR</MonedaDestino><Tasa>0.8630</Tasa>"
                + "<ImporteConvertido>17.26</ImporteConvertido><FechaTasa>2026-12-12</FechaTasa>");
            var solicitud = new SolicitudOperacion(TipoOperacion.Transferencia, "00200004", "00200001", 20.00m, "");

            Resultado<Comprobante> r = await Movimientos(t).RegistrarAsync("tok", solicitud);

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual(Ns + "IMovimientoWebService/registrarTransferencia", t.Ultima.Accion);
            Afirmar.Falso(t.Ultima.Sobre.Contains("monedaDestino"), "ya no envía moneda de recepción");
            Afirmar.Igual("USD", r.Datos!.Moneda);
            Afirmar.Igual(17.26m, r.Datos.Equivalente!.Importe);
            Afirmar.Igual("0,863 al 12/12/2026", Formato.TasaYFecha(r.Datos.Equivalente));
        });
        e.Caso("MovimientoWebService/registrarTransferencia en la misma moneda: sin acreditado aunque llegue MonedaDestino", async () =>
        {
            var t = Ok("registrarTransferencia", "<Mensaje>ok</Mensaje><NumeroMovimiento>8</NumeroMovimiento><NuevoSaldo>247.25</NuevoSaldo>"
                + "<Conversion>false</Conversion><MonedaOrigen>EUR</MonedaOrigen><MonedaDestino>EUR</MonedaDestino>");
            var solicitud = new SolicitudOperacion(TipoOperacion.Transferencia, "00200001", "00200005", 20.00m, "");

            Resultado<Comprobante> r = await Movimientos(t).RegistrarAsync("tok", solicitud);

            Afirmar.Nulo(r.Datos!.Equivalente);
            Afirmar.Igual("EUR", r.Datos.Moneda);
        });
        e.Caso("MovimientoWebService/cotizarTransferencia: parámetros con las dos cuentas y lectura de la cotización", async () =>
        {
            var t = Ok("cotizarTransferencia", "<Mensaje>Cotización obtenida</Mensaje><Conversion>true</Conversion><Importe>20.00</Importe>"
                + "<MonedaOrigen>USD</MonedaOrigen><MonedaDestino>EUR</MonedaDestino><ImporteConvertido>17.26</ImporteConvertido>"
                + "<Tasa>0.8630</Tasa><FechaTasa>2026-12-12</FechaTasa><Proveedor>Frankfurter</Proveedor>");

            Resultado<Cotizacion> r = await Movimientos(t).CotizarTransferenciaAsync("tok", "00200004", "00200001", 20.00m);

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual(Ns + "IMovimientoWebService/cotizarTransferencia", t.Ultima.Accion);
            Afirmar.Contiene("<token>tok</token><cuentaOrigen>00200004</cuentaOrigen><cuentaDestino>00200001</cuentaDestino><importe>20.00</importe>",
                             t.Ultima.Sobre);
            Afirmar.Verdadero(r.Datos!.ConConversion, "con conversión");
            Afirmar.Igual("17,26 EUR (tasa 0,863 al 12/12/2026)", Formato.Equivalente(r.Datos.Acreditado()));
        });
        e.Caso("MovimientoWebService/cotizarTransferencia sin conversión y con error del servidor", async () =>
        {
            var misma = Ok("cotizarTransferencia", "<Mensaje>ok</Mensaje><Conversion>false</Conversion><Importe>20.00</Importe>"
                + "<MonedaOrigen>USD</MonedaOrigen><MonedaDestino>USD</MonedaDestino><ImporteConvertido>20.00</ImporteConvertido>");
            var sinTasa = TransporteFalso.Responde(TransporteFalso.Respuesta("cotizarTransferencia",
                "<Estado>ERROR</Estado><Mensaje>No fue posible obtener el tipo de cambio, intente más tarde</Mensaje>"));
            var vacio = TransporteFalso.Responde(TransporteFalso.Respuesta("cotizarTransferencia", "<Estado>ERROR</Estado><Mensaje></Mensaje>"));

            Resultado<Cotizacion> r = await Movimientos(misma).CotizarTransferenciaAsync("tok", "00100001", "00200004", 20.00m);
            Afirmar.Falso(r.Datos!.ConConversion, "misma moneda");
            Afirmar.Nulo(r.Datos.Acreditado());
            Afirmar.Igual("No fue posible obtener el tipo de cambio, intente más tarde",
                          (await Movimientos(sinTasa).CotizarTransferenciaAsync("tok", "00100001", "00200001", 20.00m)).Mensaje);
            Afirmar.Igual(MovimientoSoapRepositorio.NoSePudoCotizar,
                          (await Movimientos(vacio).CotizarTransferenciaAsync("tok", "00100001", "00200001", 20.00m)).Mensaje);
        });
        e.Caso("consultarMovimientos lee lo enviado y lo recibido de una transferencia entre monedas", async () =>
        {
            var t = Ok("consultarMovimientos", "<Mensaje>ok</Mensaje><NumeroCuenta>00200001</NumeroCuenta><Moneda>EUR</Moneda><Movimientos>"
                + "<MovimientoDTO><NumeroMovimiento>2</NumeroMovimiento><Accion>INGRESO</Accion><Importe>17.26</Importe>"
                + "<CuentaReferencia>00200004</CuentaReferencia><ImporteOrigen>20.00</ImporteOrigen><MonedaOrigen>USD</MonedaOrigen>"
                + "<MonedaDestino>EUR</MonedaDestino><ImporteConvertido>17.26</ImporteConvertido><Tasa>0.8630</Tasa>"
                + "<FechaTasa>2026-12-12</FechaTasa></MovimientoDTO>"
                + "<MovimientoDTO><NumeroMovimiento>1</NumeroMovimiento><Accion>INGRESO</Accion><Importe>500</Importe></MovimientoDTO>"
                + "</Movimientos>");

            var movimientos = (await Movimientos(t).ConsultarMovimientosAsync("tok", "00200001")).Datos!.Movimientos;

            Afirmar.Igual(20.00m, movimientos[0].ImporteOrigen);
            Afirmar.Igual("USD", movimientos[0].MonedaOrigen);
            Afirmar.Igual("Enviado 20,00 USD → recibido 17,26 EUR, tasa 0,863 al 12/12/2026", Formato.Contraparte(movimientos[0]));
            Afirmar.Nulo(movimientos[1].Equivalente);
            Afirmar.Igual("", Formato.Contraparte(movimientos[1]));
        });
        e.Caso("ConversionControlador: la lista de monedas no trae la de la cuenta del cliente", async () =>
        {
            const string monedas = "<Mensaje>ok</Mensaje><Monedas><MonedaDTO><Codigo>EUR</Codigo><Nombre>Euro</Nombre></MonedaDTO>"
                + "<MonedaDTO><Codigo>USD</Codigo><Nombre>Dólar</Nombre></MonedaDTO><MonedaDTO><Codigo>JPY</Codigo><Nombre>Yen</Nombre></MonedaDTO></Monedas>";
            SesionServicio sesion = Sesion(Perfil.Cliente);
            sesion.ActualizarCuentaCliente(new Cuenta("00100001", "Ana", "EUR", 267.25m, "ACTIVO"));

            var deCliente = (await new ConversionControlador(Conversion(Ok("listarMonedas", monedas)), sesion).MonedasAsync()).Datos!;
            var todas = (await new ConversionControlador(Conversion(Ok("listarMonedas", monedas)), Sesion(Perfil.Empleado)).MonedasAsync()).Datos!;

            Afirmar.Igual("USD|JPY", string.Join("|", deCliente.Select(m => m.Codigo)));
            Afirmar.Igual(3, todas.Count);
        });
        e.Caso("ConversionControlador: en JPY el monto no admite decimales", () =>
        {
            SesionServicio sesion = Sesion(Perfil.Cliente);
            sesion.ActualizarCuentaCliente(new Cuenta("00100001", "Ana", "JPY", 30000m, "ACTIVO"));
            var controlador = new ConversionControlador(Conversion(Ok("x", "")), sesion);

            Afirmar.Igual(ValidadorDatos.ImporteJpy, controlador.Validar("", "10.5", "USD").Mensaje);
            Afirmar.Verdadero(controlador.Validar("", "1000", "USD").Valido, "sin decimales es válido");
        });
        e.Caso("Formato: tasa sin ceros y equivalente sin tasa", () =>
        {
            Afirmar.Igual("0,92404", Formato.Tasa(0.924040m));
            Afirmar.Igual("150", Formato.Tasa(150.00m));
            Afirmar.Igual("1.848 JPY", Formato.Equivalente(new Equivalente("JPY", 1848m, null, "")));
            Afirmar.Igual("", Formato.Equivalente(null));
        });

        // ---------- Pago con QR ----------
        e.Caso("QR con formato inválido: se rechaza sin consultar al servidor", async () =>
        {
            var controlador = new PagoQrControlador(new PagosFalsos(), Sesion(Perfil.Cliente));

            Resultado<Comercio> r = await controlador.AbrirAsync("00100001|500.00");

            Afirmar.Igual(CodigoQr.FormatoInvalido, r.Mensaje);
            Afirmar.Nulo(controlador.SolicitudActual);
        });
        e.Caso("Un escaneo abre una solicitud con su clave; el reintento tras un error la reutiliza", async () =>
        {
            var repo = new PagosFalsos { RespuestaPago = Resultado<Pago>.Error("Sin conexión con el servidor") };
            int n = 0;
            var controlador = new PagoQrControlador(repo, Sesion(Perfil.Cliente), () => "clave-" + ++n);
            await controlador.AbrirAsync("  " + Qr + " ");

            Afirmar.Falso((await controlador.PagarAsync("12,5")).Exito, "primer intento falla");
            repo.RespuestaPago = null;
            Resultado<Pago> r = await controlador.PagarAsync("12,5");

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual("clave-1|clave-1", string.Join("|", repo.Claves));
            Afirmar.Verdadero(controlador.SolicitudActual!.EstaCerrada, "solicitud cerrada");
            Afirmar.Igual("Pago realizado correctamente", controlador.SolicitudActual.MensajePago);
        });
        e.Caso("Tras pagar: «Este pago ya fue realizado»; un escaneo nuevo usa otra clave", async () =>
        {
            var repo = new PagosFalsos();
            int n = 0;
            var controlador = new PagoQrControlador(repo, Sesion(Perfil.Cliente), () => "clave-" + ++n);
            await controlador.AbrirAsync(Qr);
            await controlador.PagarAsync("10");

            Afirmar.Igual(PagoQrControlador.PagoRealizado, (await controlador.PagarAsync("10")).Mensaje);
            await controlador.AbrirAsync(Qr);
            await controlador.PagarAsync("10");
            Afirmar.Igual("clave-1|clave-2", string.Join("|", repo.Claves));
        });
        // revisado y aprobado por Marcos Escobar
        e.Caso("Cuenta que no está en USD: el pago con QR queda bloqueado (ECUD13)", async () =>
        {
            SesionServicio sesion = Sesion(Perfil.Cliente);
            sesion.ActualizarCuentaCliente(new Cuenta("00100001", "Ana", "EUR", 267.25m, "ACTIVO"));
            var repo = new PagosFalsos();
            var controlador = new PagoQrControlador(repo, sesion);

            Afirmar.Verdadero(controlador.BloqueadoPorMoneda, "bloqueado");
            Afirmar.Igual(PagoQrControlador.QrSoloUsd, (await controlador.AbrirAsync(Qr)).Mensaje);
            Afirmar.Nulo(controlador.SolicitudActual);
        });
        e.Caso("Cuenta en USD o moneda todavía desconocida: el pago con QR sigue disponible", () =>
        {
            SesionServicio sesion = Sesion(Perfil.Cliente);
            Afirmar.Falso(new PagoQrControlador(new PagosFalsos(), sesion).BloqueadoPorMoneda, "moneda desconocida");
            sesion.ActualizarCuentaCliente(new Cuenta("00100001", "Ana", "usd", 500m, "ACTIVO"));
            Afirmar.Falso(new PagoQrControlador(new PagosFalsos(), sesion).BloqueadoPorMoneda, "USD");
            Afirmar.Verdadero(PagoQrControlador.Bloquea("JPY"), "JPY");
            Afirmar.Falso(PagoQrControlador.Bloquea(null), "null");
        });
        e.Caso("El empleado no paga con QR", async () =>
        {
            var controlador = new PagoQrControlador(new PagosFalsos(), Sesion(Perfil.Empleado));
            Afirmar.Igual(PagoQrControlador.SoloCliente, (await controlador.AbrirAsync(Qr)).Mensaje);
        });
        e.Caso("PagoQrWebService/pagarQr: parámetros con la clave de idempotencia y lectura del pago anidado", async () =>
        {
            var t = Ok("pagarQr", "<Mensaje>Pago realizado correctamente</Mensaje><Pago><Referencia>PQR-20261212-00000015</Referencia>"
                + "<Fecha>2026-12-12T23:14:00</Fecha><Comercio>Supermercado TuMonster</Comercio><Ruc>1790012345001</Ruc>"
                + "<CuentaOrigen>00100001</CuentaOrigen><Importe>3.15</Importe><Moneda>USD</Moneda><EstadoPago>PAGADO</EstadoPago>"
                + "<NumeroMovimiento>15</NumeroMovimiento><NuevoSaldo>444.85</NuevoSaldo></Pago>");

            Resultado<Pago> r = await PagosQr(t).PagarQrAsync("tok", Qr, 3.15m, "clave-1");

            Afirmar.Verdadero(r.Exito, r.Mensaje);
            Afirmar.Igual("PQR-20261212-00000015", r.Datos!.Referencia);
            Afirmar.Igual("Supermercado TuMonster", r.Datos.Comercio);
            Afirmar.Igual(444.85m, r.Datos.NuevoSaldo);
            Afirmar.Igual(UrlBase + "PagoQrWebService.svc", t.Ultima.Url);
            Afirmar.Igual(Ns + "IPagoQrWebService/pagarQr", t.Ultima.Accion);
            Afirmar.Contiene("<token>tok</token><contenidoQr>EUREKABANK|PAY|a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0</contenidoQr>"
                             + "<importe>3.15</importe><claveIdempotencia>clave-1</claveIdempotencia>", t.Ultima.Sobre);
        });
        e.Caso("PagoQrWebService/consultarQr e historialPagos", async () =>
        {
            var qr = Ok("consultarQr", "<Mensaje>Código QR válido</Mensaje><Comercio><Nombre>Tienda Sol</Nombre><Ruc>1790000000001</Ruc>"
                + "<Direccion>Calle 1</Direccion><ContenidoQr>x</ContenidoQr></Comercio>");
            var historial = Ok("historialPagos", "<Mensaje>Consulta de pagos exitosa</Mensaje><Pagos>"
                + "<PagoDTO><Referencia>PQ-2</Referencia><Comercio>A</Comercio><Importe>1.25</Importe><EstadoPago>PAGADO</EstadoPago></PagoDTO>"
                + "<PagoDTO><Referencia>PQ-1</Referencia><Comercio>B</Comercio><Importe>3.15</Importe><EstadoPago>ANULADO</EstadoPago></PagoDTO>"
                + "</Pagos>");

            Afirmar.Igual("Tienda Sol", (await PagosQr(qr).ConsultarQrAsync("tok", Qr)).Datos!.Nombre);
            var pagos = (await PagosQr(historial).HistorialPagosAsync("tok", "00100001")).Datos!;
            Afirmar.Igual(2, pagos.Count);
            Afirmar.Verdadero(pagos[1].EstaAnulado, "anulado");
            Afirmar.Contiene("<cuenta>00100001</cuenta>", historial.Ultima.Sobre);
        });
        e.Caso("PagosControlador: el cliente ve su cuenta; el empleado escribe una válida", async () =>
        {
            var t = Ok("historialPagos", "<Mensaje>ok</Mensaje>");
            await new PagosControlador(PagosQr(t), Sesion(Perfil.Cliente)).HistorialAsync("99999999");
            Afirmar.Contiene("<cuenta>00100001</cuenta>", t.Ultima.Sobre);

            var empleado = new PagosControlador(PagosQr(t), Sesion(Perfil.Empleado));
            Afirmar.Falso((await empleado.HistorialAsync("12")).Exito, "cuenta inválida");
            Afirmar.Verdadero((await empleado.HistorialAsync("00100002")).Exito, "cuenta válida");
        });
        e.Caso("AgenciaWebService/listarAgenciasActivas: sin token y con coordenadas", async () =>
        {
            var t = Ok("listarAgenciasActivas", "<Mensaje>ok</Mensaje><Agencias><AgenciaPublicaDTO><Codigo>AGE001</Codigo>"
                + "<Nombre>Agencia Centro</Nombre><Ciudad>Quito</Ciudad><Latitud>-0.2201</Latitud><Longitud>-78.5123</Longitud>"
                + "</AgenciaPublicaDTO></Agencias>");

            Resultado<IReadOnlyList<Agencia>> r = await new AgenciaSoapRepositorio(UrlBase, t, new RedFalsa(false)).ListarAgenciasActivasAsync();

            Afirmar.Igual(1, r.Datos!.Count);
            Afirmar.Igual(-0.2201m, r.Datos[0].Latitud);
            Afirmar.Igual(Ns + "IAgenciaWebService/listarAgenciasActivas", t.Ultima.Accion);
            Afirmar.Falso(t.Ultima.Sobre.Contains("<token>"), "sin token");
        });

        return e;
    }
}
