using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Utils;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD13 Pagar con QR (solo cliente): escanear o escribir el código, ver el comercio, escribir el importe,
/// confirmar y ver el comprobante. Cada escaneo abre una solicitud con su clave de idempotencia; un reintento tras
/// un error de red reenvía la misma clave y, una vez pagada, la solicitud ya no se vuelve a enviar.
/// </summary>
public class PagoQrPage : PestanaPage
{
    private readonly PagoQrControlador _controlador;
    private readonly CampoTexto _campoQr = new() { Titulo = Textos.CampoCodigoQr, IconoDatos = Iconos.Qr, TipoRetorno = ReturnType.Done };
    private readonly Button _validar = Bloques.BotonSecundario(Textos.ValidarCodigo);
    private readonly Button _escanear = Bloques.Boton(Textos.EscanearQr);
    private readonly VerticalStackLayout _pasoComercio = new() { IsVisible = false };
    private readonly Label _comercio = new() { FontSize = 18, FontFamily = "OpenSansSemibold" };
    private readonly VerticalStackLayout _datosComercio = new();
    private readonly CampoTexto _campoImporte = new() { Titulo = Textos.CampoImporteUsd, Ayuda = "Hasta dos decimales", Teclado = Keyboard.Numeric, LargoMaximo = 13, TipoRetorno = ReturnType.Done };
    private readonly BotonCarga _pagar = new() { Texto = Textos.Pagar, Margin = new Thickness(0, 20, 0, 0) };
    private readonly VerticalStackLayout _pasoComprobante = new() { IsVisible = false };
    private readonly Label _mensajePago = new() { FontSize = 16, HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Label _importePagado = new() { FontSize = 30, FontFamily = "OpenSansSemibold", HorizontalTextAlignment = TextAlignment.Center };
    private readonly VerticalStackLayout _datosPago = new();
    private readonly VerticalStackLayout _pasoEscanear;
    private readonly AvisoError _error = new() { Margin = new Thickness(0, 16, 0, 0) };
    private bool _ocupado;

    public PagoQrPage(PagoQrControlador controlador, LoginControlador login)
        : base(login, Textos.ServicioPagarQr)
    {
        _controlador = controlador;
        BackgroundColor = Colores.Fondo;
        _comercio.TextColor = Colores.TextoOscuro;
        _mensajePago.TextColor = Colores.TextoSecundario;
        _importePagado.TextColor = Colores.TextoOscuro;

        _escanear.ImageSource = "btn_qr.png";
        _escanear.Clicked += async (_, _) => await EscanearAsync();
        _validar.Clicked += async (_, _) => await AbrirAsync(_campoQr.Texto);
        _campoQr.Completado += async (_, _) => await AbrirAsync(_campoQr.Texto);
        _campoImporte.Completado += async (_, _) => await PagarAsync();
        _pagar.Pulsado += async (_, _) => await PagarAsync();

        _pasoEscanear = new VerticalStackLayout
        {
            Children =
            {
                Bloques.Titulo(Textos.ServicioPagarQr),
                Bloques.Secundario(Textos.ServicioPagarQrDetalle, new Thickness(0, 4, 0, 0)),
                Bloques.Tarjeta(new VerticalStackLayout
                {
                    Spacing = 12,
                    Children =
                    {
                        _escanear,
                        Bloques.Secundario("o escriba el contenido del código", new Thickness(0, 4, 0, 0)),
                        _campoQr,
                        _validar,
                    },
                }, 16),
            },
        };

        var cabeceraComercio = new Grid { ColumnSpacing = 14, Padding = 16, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        cabeceraComercio.Add(Filas.Circulo(Iconos.Tienda, Colores.Primario, Colores.PrimarioSuave, 48, 26), 0);
        cabeceraComercio.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { Bloques.Etiqueta(Textos.PagoComercio), _comercio } }, 1);
        var otroCodigo = Bloques.Boton("Escanear otro código", "BotonTexto");
        otroCodigo.HorizontalOptions = LayoutOptions.Center;
        otroCodigo.Clicked += (_, _) => Reiniciar();
        _pasoComercio.Children.Add(Bloques.Tarjeta(new VerticalStackLayout { Children = { cabeceraComercio, _datosComercio } }, 0, new Thickness(0, 16, 0, 0)));
        _pasoComercio.Children.Add(Bloques.Tarjeta(_campoImporte, 16));
        _pasoComercio.Children.Add(_pagar);
        _pasoComercio.Children.Add(otroCodigo);

        Border exito = Filas.Circulo(Iconos.Exito, Colores.Ingreso, Colores.IngresoFondo, 64, 36);
        exito.HorizontalOptions = LayoutOptions.Center;
        var nuevo = Bloques.Boton(Textos.NuevoPago);
        nuevo.Margin = new Thickness(0, 20, 0, 0);
        nuevo.Clicked += (_, _) => Reiniciar();
        _pasoComprobante.Children.Add(Bloques.Tarjeta(new VerticalStackLayout
        {
            Children =
            {
                new VerticalStackLayout
                {
                    Padding = new Thickness(16, 20, 16, 16),
                    Children =
                    {
                        exito,
                        _mensajePago,
                        _importePagado,
                    },
                },
                _datosPago,
            },
        }, 0, new Thickness(0, 16, 0, 0)));
        _pasoComprobante.Children.Add(nuevo);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout { Padding = 20, Children = { _pasoEscanear, _pasoComercio, _error, _pasoComprobante } },
        };
    }

    protected override ControladorConSesion Controlador => _controlador;

    protected override void AlMostrar()
    {
        // El empleado no paga con QR: la opción no está en su menú, pero se cubre por si llega aquí.
        if (_controlador.EsEmpleado)
            _error.Texto = PagoQrControlador.SoloCliente;
        // revisado y aprobado por Marcos Escobar: cuentas que no están en USD no pagan con QR (ECUD13)
        else if (_controlador.BloqueadoPorMoneda)
        {
            _error.Texto = PagoQrControlador.QrSoloUsd;
            _escanear.IsEnabled = false;
            _validar.IsEnabled = false;
            _campoQr.IsEnabled = false;
        }
    }

    private async Task EscanearAsync()
    {
        if (_ocupado)
            return;
        string? contenido = await EscanerQrPage.EscanearAsync(this);
        if (contenido is not null)
        {
            _campoQr.Texto = contenido;
            await AbrirAsync(contenido);
        }
    }

    /// <summary>ECUD13 pasos 3 a 5: valida el formato y consulta el comercio en el servidor.</summary>
    private async Task AbrirAsync(string? contenido)
    {
        if (_ocupado)
            return;
        _error.Texto = null;
        _campoQr.QuitarFoco();
        Ocupado(true);
        Resultado<Comercio> resultado;
        try
        {
            resultado = await _controlador.AbrirAsync(contenido);
        }
        catch (Exception)
        {
            resultado = Resultado<Comercio>.Error(Textos.ErrorInesperado);
        }
        Ocupado(false);

        if (resultado.SesionExpirada)
        {
            await VolverAlLoginAsync(resultado.Mensaje);
            return;
        }
        if (!resultado.Exito)
        {
            _error.Texto = resultado.Mensaje;
            return;
        }

        Comercio comercio = resultado.Datos!;
        _comercio.Text = comercio.Nombre;
        Filas.Llenar(_datosComercio,
        [
            Filas.Dato(Textos.DatoRuc, string.IsNullOrEmpty(comercio.Ruc) ? Formato.SinDato : comercio.Ruc),
            Filas.Dato(Textos.AgenciasDireccion, string.IsNullOrEmpty(comercio.Direccion) ? Formato.SinDato : comercio.Direccion),
            Filas.Dato(Textos.DatoCuentaOrigen, _controlador.CuentaOrigen ?? Formato.SinDato),
        ]);
        _campoImporte.Texto = "";
        _pasoEscanear.IsVisible = false;
        _pasoComprobante.IsVisible = false;
        _pasoComercio.IsVisible = true;
        _campoImporte.Enfocar();
    }

    /// <summary>ECUD13 pasos 6 a 12: importe, confirmación y pago con la clave de la solicitud.</summary>
    private async Task PagarAsync()
    {
        if (_ocupado || _controlador.SolicitudActual is not PagoQrControlador.Solicitud solicitud)
            return;
        _error.Texto = null;
        if (solicitud.EstaCerrada)
        {
            _error.Texto = PagoQrControlador.PagoRealizado;
            return;
        }
        string? errorImporte = _controlador.ErrorImporte(_campoImporte.Texto);
        if (errorImporte is not null)
        {
            _campoImporte.MostrarError(errorImporte);
            return;
        }
        _campoImporte.QuitarFoco();

        decimal importe = ValidadorDatos.ConvertirImporte(_campoImporte.Texto)!.Value;
        string pregunta = string.Format(Textos.ConfirmarPagoPregunta, Formato.Importe(importe, "USD"),
                                        solicitud.Comercio.Nombre, _controlador.CuentaOrigen);
        if (!await DisplayAlertAsync(Textos.ConfirmarPago, pregunta, Textos.Pagar, Textos.Cancelar))
            return;

        Ocupado(true);
        Resultado<Pago> resultado;
        try
        {
            resultado = await _controlador.PagarAsync(_campoImporte.Texto);
        }
        catch (Exception)
        {
            resultado = Resultado<Pago>.Error(Textos.ErrorInesperado);
        }
        Ocupado(false);

        if (resultado.SesionExpirada)
        {
            await VolverAlLoginAsync(resultado.Mensaje);
            return;
        }
        if (!resultado.Exito)
        {
            // La solicitud sigue abierta con la misma clave: «Pagar» otra vez no duplica el cobro.
            _error.Texto = resultado.Mensaje;
            return;
        }
        MostrarComprobante(solicitud);
    }

    private void MostrarComprobante(PagoQrControlador.Solicitud solicitud)
    {
        Pago pago = solicitud.Pago!;
        _mensajePago.Text = solicitud.MensajePago;
        _importePagado.Text = Formato.Importe(pago.Importe, pago.Moneda);
        Filas.Llenar(_datosPago, ComprobantePagoPage.Datos(pago));
        _pasoComercio.IsVisible = false;
        _pasoComprobante.IsVisible = true;
    }

    private void Reiniciar()
    {
        _controlador.NuevoPago();
        _error.Texto = null;
        _campoQr.Texto = "";
        _campoImporte.Texto = "";
        _pasoComercio.IsVisible = false;
        _pasoComprobante.IsVisible = false;
        _pasoEscanear.IsVisible = true;
    }

    private void Ocupado(bool activo)
    {
        _ocupado = activo;
        _pagar.Cargando = activo;
        _escanear.IsEnabled = !activo;
        _validar.IsEnabled = !activo;
        _campoQr.IsEnabled = !activo;
        _campoImporte.IsEnabled = !activo;
    }
}
