using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GestionVehiculos.Cliente;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Wpf.Mdi;
using Microsoft.Extensions.DependencyInjection;

namespace GestionVehiculos.Wpf.Vistas;

public partial class VistaMaestroVehiculos : UserControl
{
    private const int TamanoPagina = 25;
    private const string TodosLosEstados = "Todos los estados";

    private readonly ClienteApiVehiculos _api = App.Servicios.GetRequiredService<ClienteApiVehiculos>();
    private readonly GestorMdi _mdi;
    private int _pagina = 1;
    private int _totalPaginas = 1;
    private bool _iniciada;

    public VistaMaestroVehiculos(GestorMdi mdi)
    {
        InitializeComponent();
        _mdi = mdi;

        ComboEstado.ItemsSource = new[] { TodosLosEstados }.Concat(Enum.GetNames<EstadoVehiculo>()).ToList();
        ComboEstado.SelectedIndex = 0;

        Loaded += async (_, _) =>
        {
            if (_iniciada)
                return;
            _iniciada = true;
            await RecargarAsync();
        };
    }

    public async Task RecargarAsync()
    {
        Progreso.Visibility = Visibility.Visible;
        try
        {
            var filtro = new FiltroVehiculos
            {
                Texto = string.IsNullOrWhiteSpace(TextoBusqueda.Text) ? null : TextoBusqueda.Text.Trim(),
                Estado = ComboEstado.SelectedItem is string estado && estado != TodosLosEstados
                    ? Enum.Parse<EstadoVehiculo>(estado)
                    : null
            };

            var resultado = await _api.ListarAsync(filtro, _pagina, TamanoPagina);

            if (resultado.TotalPaginas > 0 && _pagina > resultado.TotalPaginas)
            {
                _pagina = resultado.TotalPaginas;
                resultado = await _api.ListarAsync(filtro, _pagina, TamanoPagina);
            }

            Tabla.ItemsSource = resultado.Elementos;
            _totalPaginas = Math.Max(1, resultado.TotalPaginas);
            TextoTotal.Text = $"{resultado.Total} registros";
            TextoPagina.Text = $"Página {_pagina} de {_totalPaginas}";
            BotonAnterior.IsEnabled = _pagina > 1;
            BotonSiguiente.IsEnabled = _pagina < _totalPaginas;
        }
        catch (ExcepcionApi ex)
        {
            App.MostrarError(ex);
        }
        finally
        {
            Progreso.Visibility = Visibility.Collapsed;
        }
    }

    private async Task BuscarDesdePrimeraPaginaAsync()
    {
        _pagina = 1;
        await RecargarAsync();
    }

    private async void Buscar_Click(object sender, RoutedEventArgs e) => await BuscarDesdePrimeraPaginaAsync();

    private async void TextoBusqueda_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await BuscarDesdePrimeraPaginaAsync();
    }

    private async void ComboEstado_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_iniciada)
            await BuscarDesdePrimeraPaginaAsync();
    }

    private async void Anterior_Click(object sender, RoutedEventArgs e)
    {
        if (_pagina <= 1) return;
        _pagina--;
        await RecargarAsync();
    }

    private async void Siguiente_Click(object sender, RoutedEventArgs e)
    {
        if (_pagina >= _totalPaginas) return;
        _pagina++;
        await RecargarAsync();
    }

    private void Nuevo_Click(object sender, RoutedEventArgs e) =>
        VistaDetalleVehiculo.Abrir(_mdi, null, RecargarAsync);

    private void EditarFila_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Vehiculo vehiculo })
            VistaDetalleVehiculo.Abrir(_mdi, vehiculo.Id, RecargarAsync);
    }

    private void Tabla_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Tabla.SelectedItem is Vehiculo vehiculo)
            VistaDetalleVehiculo.Abrir(_mdi, vehiculo.Id, RecargarAsync);
    }

    private async void EliminarFila_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Vehiculo vehiculo })
            return;

        var respuesta = MessageBox.Show(
            $"¿Eliminar el {vehiculo.Marca} {vehiculo.Modelo} (Id {vehiculo.Id})?",
            "Confirmar eliminación", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (respuesta != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.EliminarAsync(vehiculo.Id);
            await RecargarAsync();
        }
        catch (ExcepcionApi ex)
        {
            App.MostrarError(ex);
        }
    }
}
