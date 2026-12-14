using MOV_EUREKABANK_DOTNET_SOAP.Controlador;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Data;
using MOV_EUREKABANK_DOTNET_SOAP.Modelos.Enums;
using MOV_EUREKABANK_DOTNET_SOAP.Utils;
using MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// ECUD10 Convertir moneda: el usuario elige el monto y la moneda; el servidor calcula el equivalente con su
/// tasa (Frankfurter) y no registra nada. «Transferir este monto» lleva el monto a Operaciones.
/// </summary>
public class ConversionPage : PestanaPage
{
    private readonly ConversionControlador _controlador;
    private readonly CampoTexto _campoCuenta = new() { Titulo = Textos.CampoCuenta, IconoDatos = Iconos.Tarjeta, Teclado = Keyboard.Numeric, LargoMaximo = 8, TipoRetorno = ReturnType.Next };
    private readonly CampoTexto _campoImporte = new() { Titulo = Textos.CampoMontoCuenta, Ayuda = Textos.OpImporteAyuda, Teclado = Keyboard.Numeric, LargoMaximo = 13, TipoRetorno = ReturnType.Done };
    private readonly CampoSelector _campoMoneda = new() { Titulo = Textos.CampoMoneda, IconoDatos = Iconos.Divisas };
    private readonly Label _cuentaCliente = new();
    private readonly Border _tarjetaCliente;
    private readonly AvisoError _error = new() { Margin = new Thickness(0, 16, 0, 0) };
    private readonly BotonCarga _convertir = new() { Texto = Textos.Convertir, Margin = new Thickness(0, 20, 0, 0) };
    private readonly VerticalStackLayout _resultado = new() { IsVisible = false };
    private readonly Label _destacado = new() { FontSize = 30, FontFamily = "OpenSansSemibold", HorizontalTextAlignment = TextAlignment.Center };
    private readonly VerticalStackLayout _datos = new();
    private Conversion? _ultima;
    private bool _monedasCargadas;
    private bool _cargandoMonedas;
    private bool _convirtiendo;

    public ConversionPage(ConversionControlador controlador, LoginControlador login)
        : base(login, Textos.ServicioConversion)
    {
        _controlador = controlador;
        BackgroundColor = Colores.Fondo;
        _destacado.TextColor = Colores.TextoOscuro;
        _tarjetaCliente = Bloques.TarjetaCuenta(Textos.DesdeSuCuenta, _cuentaCliente);
        _campoMoneda.Ayuda = Textos.CargandoMonedas;

        var transferir = Bloques.BotonSecundario(Textos.TransferirEsteMonto);
        transferir.Margin = new Thickness(0, 16, 0, 0);
        transferir.Clicked += async (_, _) => await TransferirAsync();
        var nota = Bloques.Secundario(Textos.ConversionNota, new Thickness(0, 12, 0, 0));
        nota.FontSize = 13;
        _resultado.Children.Add(Bloques.Tarjeta(new VerticalStackLayout
        {
            Children =
            {
                new VerticalStackLayout { Padding = new Thickness(16, 16, 16, 8), Children = { Bloques.Etiqueta(Textos.DatoEquivalente), _destacado } },
                _datos,
            },
        }, 0, new Thickness(0, 24, 0, 0)));
        _resultado.Children.Add(nota);
        _resultado.Children.Add(transferir);

        _campoCuenta.Completado += (_, _) => _campoImporte.Enfocar();
        _campoImporte.Completado += async (_, _) => await ConvertirAsync();
        _convertir.Pulsado += async (_, _) => await ConvertirAsync();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Children =
                {
                    Bloques.Titulo("¿Cuánto desea convertir?"),
                    Bloques.Secundario(Textos.ServicioConversionDetalle, new Thickness(0, 4, 0, 0)),
                    _tarjetaCliente,
                    Bloques.Tarjeta(new VerticalStackLayout { Spacing = 12, Children = { _campoCuenta, _campoImporte, _campoMoneda } }, 16),
                    _error,
                    _convertir,
                    _resultado,
                },
            },
        };
    }

    protected override ControladorConSesion Controlador => _controlador;

    protected override void AlMostrar()
    {
        _campoCuenta.IsVisible = _controlador.PideCuenta;
        _tarjetaCliente.IsVisible = !_controlador.PideCuenta;
        _cuentaCliente.Text = _controlador.CuentaSesion;
        // revisado y aprobado por Marcos Escobar: «Monto (EUR)» con la moneda de la cuenta del cliente
        string? moneda = _controlador.MonedaSesion;
        _campoImporte.Titulo = moneda is null ? Textos.CampoMontoCuenta : string.Format(Textos.CampoMontoMoneda, moneda);
        _campoImporte.Ayuda = Formato.Decimales(moneda) == 0 ? Textos.OpImporteAyudaJpy : Textos.OpImporteAyuda;
        _ = CargarMonedasAsync();
    }

    /// <summary>Paso 2: las monedas vienen del servidor (listarMonedas), sin la de la cuenta del cliente.</summary>
    private async Task CargarMonedasAsync()
    {
        if (_monedasCargadas || _cargandoMonedas)
            return;
        _cargandoMonedas = true;
        Resultado<IReadOnlyList<Moneda>> resultado;
        try
        {
            resultado = await _controlador.MonedasAsync();
        }
        catch (Exception)
        {
            resultado = Resultado<IReadOnlyList<Moneda>>.Error(Textos.ErrorInesperado);
        }
        _cargandoMonedas = false;

        if (!resultado.Exito)
        {
            _campoMoneda.Ayuda = null;
            _error.Texto = resultado.Mensaje;
            return;
        }
        _monedasCargadas = true;
        _campoMoneda.Ayuda = null;
        _campoMoneda.Opciones(resultado.Datos!.Select(m => m.Etiqueta));
    }

    private async Task ConvertirAsync()
    {
        if (_convirtiendo)
            return;
        _error.Texto = null;
        if (!_monedasCargadas)
        {
            await CargarMonedasAsync();
            if (!_monedasCargadas)
                return;
        }

        ValidacionResultado validacion = _controlador.Validar(_campoCuenta.Texto, _campoImporte.Texto, _campoMoneda.Seleccion);
        if (!validacion.Valido)
        {
            switch (validacion.Campo)
            {
                case Campo.Cuenta: _campoCuenta.MostrarError(validacion.Mensaje); break;
                case Campo.Importe: _campoImporte.MostrarError(validacion.Mensaje); break;
                case Campo.Moneda: _campoMoneda.MostrarError(validacion.Mensaje); break;
                default: _error.Texto = validacion.Mensaje; break;
            }
            return;
        }

        _campoCuenta.QuitarFoco();
        _campoImporte.QuitarFoco();
        _convirtiendo = true;
        _convertir.Cargando = true;
        Resultado<Conversion> resultado;
        try
        {
            resultado = await _controlador.ConvertirAsync(_campoCuenta.Texto, _campoImporte.Texto, _campoMoneda.Seleccion);
        }
        catch (Exception)
        {
            resultado = Resultado<Conversion>.Error(Textos.ErrorInesperado);
        }
        _convirtiendo = false;
        _convertir.Cargando = false;

        if (resultado.SesionExpirada)
        {
            await VolverAlLoginAsync(resultado.Mensaje);
            return;
        }
        if (!resultado.Exito)
        {
            _resultado.IsVisible = false;
            _error.Texto = resultado.Mensaje;
            return;
        }
        Mostrar(resultado.Datos!);
    }

    /// <summary>Paso 9: monto, equivalente, tasa, fecha de la tasa, saldo que quedaría y proveedor.</summary>
    private void Mostrar(Conversion conversion)
    {
        _ultima = conversion;
        _destacado.Text = Formato.Importe(conversion.ImporteConvertido, conversion.MonedaDestino);
        Filas.Llenar(_datos,
        [
            Filas.Dato(Textos.DatoImporte, Formato.Importe(conversion.Importe, conversion.MonedaOrigen)),
            // revisado y aprobado por Marcos Escobar: la tasa y el saldo van con la moneda de la cuenta
            Filas.Dato(string.Format(Textos.DatoTasa, conversion.MonedaOrigen, conversion.MonedaDestino), Formato.Tasa(conversion.Tasa)),
            Filas.Dato(Textos.DatoFechaTasa, Formato.Fecha(conversion.FechaTasa)),
            Filas.Dato(Textos.DatoSaldoRestante, Formato.Importe(conversion.SaldoRestante, conversion.MonedaOrigen)),
            Filas.Dato(Textos.DatoProveedor, string.IsNullOrEmpty(conversion.Proveedor) ? Formato.SinDato : conversion.Proveedor),
        ]);
        _resultado.IsVisible = true;
    }

    /// <summary>Lleva el monto y (empleado) la cuenta de origen al formulario de transferencia (revisado y aprobado por Marcos Escobar).</summary>
    private async Task TransferirAsync()
    {
        if (_ultima is null)
            return;
        var parametros = new Dictionary<string, object>
        {
            ["tipo"] = TipoOperacion.Transferencia.ToString(),
            ["importe"] = _ultima.Importe.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (_controlador.PideCuenta)
            parametros["cuenta"] = _ultima.Cuenta;
        await Shell.Current.GoToAsync(NavegacionSesion.RutaOperaciones, parametros);
    }
}
