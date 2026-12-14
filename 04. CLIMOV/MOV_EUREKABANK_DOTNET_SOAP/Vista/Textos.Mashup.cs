namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>Textos de las pantallas del mashup (strings_mashup.xml del cliente Android).</summary>
public static partial class Textos
{
    public const string PestanaServicios = "Servicios";
    public const string ServiciosTitulo = "Servicios EurekaBank";
    public const string ServiciosSubtitulo = "Mashup con datos del banco y servicios externos";

    public const string ServicioConversion = "Conversión de moneda";
    public const string ServicioConversionDetalle = "Equivalente de un monto en otra moneda (informativo)";
    public const string ServicioPagarQr = "Pagar con QR";
    public const string ServicioPagarQrDetalle = "Escanee el código del comercio y pague desde su cuenta";
    public const string ServicioMisPagos = "Mis pagos";
    public const string ServicioPagosEmpleado = "Pagos QR de una cuenta";
    public const string ServicioPagosDetalle = "Historial de pagos con QR y comprobantes";
    public const string ServicioPagosEmpleadoDetalle = "Historial de pagos con QR de una cuenta y sus comprobantes";
    public const string ServicioAgencias = "Agencias y rutas";
    public const string ServicioAgenciasDetalle = "Mapa de agencias y la mejor ruta desde su ubicación";
    public const string LoginVerAgencias = "Ver agencias y rutas";

    public const string CampoCuenta = "Número de cuenta";
    public const string Consultar = "Consultar";
    public const string Cerrar = "Cerrar";
    public const string DesdeSuCuenta = "Desde su cuenta";

    public const string CampoMoneda = "Moneda de destino";
    public const string Convertir = "Convertir";
    public const string ConversionNota = "La conversión es informativa: no registra movimientos ni cambia el saldo.";
    // revisado y aprobado por Marcos Escobar: cuentas multimoneda
    public const string DatoTasa = "Tasa {0} → {1}";
    public const string CampoMontoMoneda = "Monto ({0})";
    public const string CampoMontoCuenta = "Monto (en la moneda de la cuenta)";
    public const string DatoImporte = "Importe";
    public const string DatoEquivalente = "Equivalente";
    public const string DatoFechaTasa = "Fecha de la tasa";
    public const string DatoSaldoRestante = "Saldo que quedaría";
    public const string DatoProveedor = "Proveedor";
    public const string TransferirEsteMonto = "Transferir este monto";
    public const string CargandoMonedas = "Cargando monedas…";
    // revisado y aprobado por Marcos Escobar: transferencia entre cuentas de distinta moneda (ECUD3 FA11)
    public const string OpImporte = "Importe";
    public const string OpImporteMoneda = "Importe ({0})";
    public const string OpImporteAyuda = "Hasta dos decimales";
    public const string OpImporteAyudaJpy = "Mayor que 0, sin decimales";
    public const string OpRecibira = "Recibirá {0}";
    public const string CompDebitado = "Importe debitado";
    public const string CompAcreditado = "Importe acreditado";
    public const string CompTasa = "Tasa";

    public const string AgenciasTitulo = "Agencias y rutas";
    public const string OsmAtribucion = "© OpenStreetMap contributors";
    public const string OsmUrlCopyright = "https://www.openstreetmap.org/copyright";
    public const string AgenciasBuscar = "Buscar por ciudad o nombre";
    public const string AgenciasMiUbicacion = "Usar mi ubicación";
    public const string AgenciasElegirOrigen = "Elegir punto de partida";
    public const string AgenciasOrigenManual = "Toque en el mapa su punto de partida";
    public const string AgenciasUsarCoordenadas = "Usar coordenadas";
    public const string AgenciasTocarMapa = "Tocar el mapa";
    public const string AgenciasLimpiarFiltro = "Limpiar filtro";
    public const string AgenciasBuscandoUbicacion = "Obteniendo su ubicación…";
    public const string AgenciasConUbicacion = "Agencias de la más cercana a la más lejana";
    public const string AgenciasOrigenElegido = "Distancias desde el punto de partida elegido";
    public const string AgenciasADistancia = "{0} · {1}";
    public const string AgenciasTelefono = "Teléfono";
    public const string AgenciasCorreo = "Correo";
    public const string AgenciasHorario = "Horario";
    public const string AgenciasServicios = "Servicios";
    public const string AgenciasDireccion = "Dirección";
    public const string AgenciasLineaRecta = "Distancia en línea recta";
    public const string AgenciasComoLlegar = "Cómo llegar";
    public const string AgenciasIndicaciones = "Indicaciones";
    public const string AgenciasRecomendada = "Recomendada";
    public const string AgenciasMasCorta = "Más corta";
    public const string CampoLatitud = "Latitud";
    public const string CampoLongitud = "Longitud";

    public const string EscanearQr = "Escanear código QR";
    public const string EscanearIndicacion = "Apunte la cámara al código QR del comercio";
    public const string CampoCodigoQr = "Código del QR (ingreso manual)";
    public const string ValidarCodigo = "Validar código";
    public const string PagoComercio = "Comercio";
    public const string DatoRuc = "RUC";
    public const string CampoImporteUsd = "Importe (USD)";
    public const string ConfirmarPago = "Confirmar pago";
    public const string ConfirmarPagoPregunta = "¿Pagar {0} a {1} desde la cuenta {2}?";
    public const string Pagar = "Pagar";
    public const string NuevoPago = "Nuevo pago";
    public const string ComprobantePago = "Comprobante de pago";
    public const string DatoReferencia = "Referencia";
    public const string DatoFecha = "Fecha";
    public const string DatoCuentaOrigen = "Cuenta de origen";
    public const string DatoMovimiento = "N.º de movimiento";
    public const string DatoNuevoSaldo = "Nuevo saldo";
    public const string DatoEstado = "Estado";
    public const string PagosVacio = "La cuenta no tiene pagos con QR";
    public const string PermisoCamaraNegado = "No se pudo acceder a la cámara. Ingrese el código manualmente."; // revisado y aprobado por Marcos Escobar: mensaje del ECUD13
}
