using Microsoft.Maui.Controls.Shapes;

namespace MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

// revisado y aprobado por Marcos Escobar
/// <summary>
/// Lista desplegable con el mismo contorno, título, ayuda y error que <see cref="CampoTexto"/>
/// (el ExposedDropdownMenu del cliente Android).
/// </summary>
public class CampoSelector : ContentView
{
    private readonly Border _caja;
    private readonly Icono _icono = new() { Tamano = 22, Margin = new Thickness(0, 0, 12, 0), IsVisible = false };
    private readonly Label _titulo = new() { FontSize = 12 };
    private readonly Picker _lista = new() { FontSize = 16, Margin = new Thickness(-4, -6, 0, -4) };
    private readonly Label _pie = new() { FontSize = 12, Margin = new Thickness(14, 4, 14, 0), IsVisible = false };
    private string? _ayuda;
    private string? _error;

    public CampoSelector()
    {
        _icono.Color = Colores.TextoSecundario;
        _titulo.TextColor = Colores.TextoSecundario;
        _lista.TextColor = Colores.TextoOscuro;

        var textos = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { _titulo, _lista } };
        var fila = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
        };
        fila.Add(_icono, 0);
        fila.Add(textos, 1);
        fila.Add(new Icono { Datos = "M7,10l5,5 5,-5z", Color = Colores.TextoSecundario, Tamano = 24 }, 2);

        _caja = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Colores.BordeCampo,
            BackgroundColor = Colors.White,
            Padding = new Thickness(14, 6, 10, 6),
            MinimumHeightRequest = 60,
            Content = fila,
        };
        _caja.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _lista.Focus()) });
        _lista.SelectedIndexChanged += (_, _) =>
        {
            Error = null;
            SeleccionCambiada?.Invoke(this, EventArgs.Empty);
        };

        Content = new VerticalStackLayout { Spacing = 0, Children = { _caja, _pie } };
    }

    public event EventHandler? SeleccionCambiada;

    public string Titulo
    {
        get => _titulo.Text;
        set
        {
            _titulo.Text = value;
            _lista.Title = value;
        }
    }

    public string? IconoDatos
    {
        get => _icono.Datos;
        set
        {
            _icono.Datos = value;
            _icono.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    public string? Ayuda
    {
        get => _ayuda;
        set
        {
            _ayuda = value;
            ActualizarPie();
        }
    }

    public string? Error
    {
        get => _error;
        set
        {
            _error = value;
            ActualizarPie();
        }
    }

    /// <summary>Reemplaza las opciones; conserva la elegida si sigue en la lista, si no elige la primera.</summary>
    public void Opciones(IEnumerable<string> opciones)
    {
        string? anterior = Seleccion;
        var lista = opciones.ToList();
        _lista.ItemsSource = lista;
        int indice = anterior is null ? -1 : lista.IndexOf(anterior);
        _lista.SelectedIndex = indice >= 0 ? indice : lista.Count > 0 ? 0 : -1;
    }

    public string? Seleccion
    {
        get => _lista.SelectedItem as string;
        set
        {
            if (_lista.ItemsSource is IList<string> lista)
            {
                int indice = value is null ? -1 : lista.IndexOf(value);
                if (indice >= 0)
                    _lista.SelectedIndex = indice;
            }
        }
    }

    /// <summary>Elige la primera opción que cumpla la condición; devuelve false si ninguna la cumple.</summary>
    public bool Elegir(Func<string, bool> condicion)
    {
        if (_lista.ItemsSource is not IList<string> lista)
            return false;
        for (int i = 0; i < lista.Count; i++)
        {
            if (condicion(lista[i]))
            {
                _lista.SelectedIndex = i;
                return true;
            }
        }
        return false;
    }

    public int Indice
    {
        get => _lista.SelectedIndex;
        set => _lista.SelectedIndex = value;
    }

    public void MostrarError(string? mensaje)
    {
        Error = mensaje;
        _lista.Focus();
    }

    private void ActualizarPie()
    {
        bool hayError = !string.IsNullOrEmpty(_error);
        _pie.Text = hayError ? _error : _ayuda;
        _pie.TextColor = hayError ? Colores.TextoError : Colores.TextoSecundario;
        _pie.IsVisible = !string.IsNullOrEmpty(_pie.Text);
        _caja.Stroke = hayError ? Colores.TextoError : Colores.BordeCampo;
        _caja.StrokeThickness = hayError ? 2 : 1;
        _titulo.TextColor = hayError ? Colores.TextoError : Colores.TextoSecundario;
    }
}
