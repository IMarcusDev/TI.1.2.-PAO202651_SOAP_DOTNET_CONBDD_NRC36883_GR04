namespace MOV_EUREKABANK_DOTNET_SOAP.Vista.Componentes;

// revisado y aprobado por Marcos Escobar
/// <summary>Piezas comunes de las pantallas del mashup hechas en código, con los estilos de Eureka.xaml.</summary>
public static class Bloques
{
    public static Border Tarjeta(View contenido, double relleno = 0, Thickness? margen = null)
    {
        var tarjeta = new Border { Content = contenido, Padding = relleno, Margin = margen ?? new Thickness(0, 16, 0, 0) };
        tarjeta.SetDynamicResource(VisualElement.StyleProperty, "Tarjeta");
        tarjeta.Padding = relleno;
        return tarjeta;
    }

    public static Label Titulo(string texto, Thickness? margen = null)
    {
        var etiqueta = new Label { Text = texto, Margin = margen ?? new Thickness(0) };
        etiqueta.SetDynamicResource(VisualElement.StyleProperty, "TituloSeccion");
        return etiqueta;
    }

    public static Label Secundario(string texto, Thickness? margen = null)
    {
        var etiqueta = new Label { Text = texto, Margin = margen ?? new Thickness(0) };
        etiqueta.SetDynamicResource(VisualElement.StyleProperty, "Secundario");
        return etiqueta;
    }

    public static Label Etiqueta(string texto)
    {
        var etiqueta = new Label { Text = texto };
        etiqueta.SetDynamicResource(VisualElement.StyleProperty, "Etiqueta");
        return etiqueta;
    }

    public static Button Boton(string texto, string estilo = "BotonPrimario")
    {
        var boton = new Button { Text = texto };
        boton.SetDynamicResource(VisualElement.StyleProperty, estilo);
        return boton;
    }

    /// <summary>Botón con contorno azul sobre fondo claro (acciones secundarias).</summary>
    public static Button BotonSecundario(string texto)
        => new()
        {
            Text = texto,
            BackgroundColor = Colors.White,
            TextColor = Colores.Primario,
            BorderColor = Colores.Primario,
            BorderWidth = 1,
            CornerRadius = 12,
            FontFamily = "OpenSansSemibold",
            FontSize = 15,
            HeightRequest = 48,
        };

    /// <summary>Estado vacío con Mike en un círculo sobre el aviso, como en Inicio y Movimientos.</summary>
    public static VerticalStackLayout EstadoVacio(string texto)
    {
        var aviso = Secundario(texto);
        aviso.HorizontalTextAlignment = TextAlignment.Center;
        return new VerticalStackLayout
        {
            Padding = 24,
            Spacing = 12,
            Children =
            {
                new Image { Source = "monstruo_mike.png", WidthRequest = 64, HeightRequest = 64, HorizontalOptions = LayoutOptions.Center },
                aviso,
            },
        };
    }

    /// <summary>Tarjeta «Desde su cuenta» del cliente, la misma de Operaciones.</summary>
    public static Border TarjetaCuenta(string titulo, Label numero)
    {
        numero.FontSize = 18;
        numero.FontFamily = "OpenSansSemibold";
        numero.CharacterSpacing = 0.8;
        numero.TextColor = Colores.TextoOscuro;
        var fila = new Grid { ColumnSpacing = 14, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        fila.Add(Filas.Circulo(Iconos.Tarjeta, Colores.Primario, Colores.PrimarioSuave, 44, 24), 0);
        fila.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { Etiqueta(titulo), numero } }, 1);
        return Tarjeta(fila, 16);
    }
}
