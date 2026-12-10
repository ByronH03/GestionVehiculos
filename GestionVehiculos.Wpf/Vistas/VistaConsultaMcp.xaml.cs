using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GestionVehiculos.Cliente;
using Microsoft.Extensions.DependencyInjection;

namespace GestionVehiculos.Wpf.Vistas;

public partial class VistaConsultaMcp : UserControl
{
    private static readonly string[] Ejemplos =
    [
        "¿Cuántos Toyota hay de menos de 30.000 €?",
        "precio medio de BMW",
        "muéstrame los vehículos vendidos",
        "coches desde 2016 de más de 40k",
        "¿qué marcas hay?",
        "algo familiar y barato para una familia con niños"
    ];

    private readonly ClienteApiVehiculos _api = App.Servicios.GetRequiredService<ClienteApiVehiculos>();

    public VistaConsultaMcp()
    {
        InitializeComponent();

        foreach (var ejemplo in Ejemplos)
        {
            var boton = new Button { Content = ejemplo, Style = (Style)FindResource("BotonFila"), Margin = new Thickness(0, 2, 6, 2) };
            boton.Click += async (_, _) =>
            {
                TextoPregunta.Text = ejemplo;
                await PreguntarAsync();
            };
            PanelEjemplos.Children.Add(boton);
        }

        Loaded += (_, _) => TextoPregunta.Focus();
    }

    private async void Preguntar_Click(object sender, RoutedEventArgs e) => await PreguntarAsync();

    private async void TextoPregunta_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await PreguntarAsync();
    }

    private async Task PreguntarAsync()
    {
        var pregunta = TextoPregunta.Text.Trim();
        if (pregunta.Length == 0)
            return;

        BotonPreguntar.IsEnabled = false;
        Progreso.Visibility = Visibility.Visible;
        TextoEnrutado.Text = "Consultando...";
        try
        {
            var r = await _api.ConsultarMcpAsync(pregunta);

            var argumentos = r.Argumentos.Count == 0
                ? ""
                : "  ·  argumentos: " + string.Join(", ", r.Argumentos.Select(a => $"{a.Key}={a.Value}"));

            TextoEnrutado.Text = $"Resuelto por: {r.EnrutadorUsado}" +
                                 (r.Herramienta is null ? "" : $"  ·  herramienta MCP: {r.Herramienta}") + argumentos;
            TextoRespuesta.Text = r.Respuesta;
            Tabla.ItemsSource = r.Vehiculos;
        }
        catch (ExcepcionApi ex)
        {
            TextoEnrutado.Text = string.Empty;
            TextoRespuesta.Text = ex.Message;
            if (ex.SesionCaducada)
                App.MostrarError(ex);
        }
        finally
        {
            BotonPreguntar.IsEnabled = true;
            Progreso.Visibility = Visibility.Collapsed;
        }
    }
}
