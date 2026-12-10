using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using GestionVehiculos.Cliente;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Wpf.Mdi;
using Microsoft.Extensions.DependencyInjection;

namespace GestionVehiculos.Wpf.Vistas;

public partial class VistaDetalleVehiculo : UserControl
{
    private readonly ClienteApiVehiculos _api = App.Servicios.GetRequiredService<ClienteApiVehiculos>();
    private readonly int? _id;
    private readonly Func<Task>? _alCambiar;
    private bool _cargado;

    public VistaDetalleVehiculo(int? id, Func<Task>? alCambiar)
    {
        InitializeComponent();
        _id = id;
        _alCambiar = alCambiar;

        ComboEstado.ItemsSource = Enum.GetValues<EstadoVehiculo>();
        ComboEstado.SelectedItem = EstadoVehiculo.Disponible;

        TextoTitulo.Text = id is null ? "Nuevo vehículo" : "Editar vehículo";
        BotonEliminar.Visibility = id is null ? Visibility.Collapsed : Visibility.Visible;

        Loaded += async (_, _) => await CargarAsync();
    }

    public event EventHandler? CerrarSolicitado;

    public static void Abrir(GestorMdi mdi, int? id, Func<Task>? alCambiar)
    {
        var vista = new VistaDetalleVehiculo(id, alCambiar);
        var titulo = id is null ? "Nuevo vehículo (Detail)" : $"Vehículo {id} · Ficha (Detail)";
        var ventana = mdi.Abrir(titulo, vista, 640, 500);
        vista.CerrarSolicitado += (_, _) => mdi.Cerrar(ventana);
    }

    private async Task CargarAsync()
    {
        if (_id is null || _cargado)
            return;
        _cargado = true;

        await EjecutarAsync(async () =>
        {
            var vehiculo = await _api.ObtenerAsync(_id.Value);
            if (vehiculo is null)
            {
                TextoError.Text = "Este vehículo ya no existe.";
                BotonGuardar.IsEnabled = false;
                return;
            }

            TextoId.Text = vehiculo.Id.ToString();
            TextoMarca.Text = vehiculo.Marca;
            TextoModelo.Text = vehiculo.Modelo;
            TextoAno.Text = vehiculo.Ano.ToString();
            TextoPrecio.Text = vehiculo.Precio.ToString("N2");
            ComboEstado.SelectedItem = vehiculo.Estado;
            TextoDescripcion.Text = vehiculo.Descripcion;
        });
    }

    private async void Guardar_Click(object sender, RoutedEventArgs e)
    {
        var vehiculo = LeerFormulario(out var error);
        if (vehiculo is null)
        {
            TextoError.Text = error;
            return;
        }

        await EjecutarAsync(async () =>
        {
            if (_id is null)
                await _api.CrearAsync(vehiculo);
            else
                await _api.ActualizarAsync(vehiculo);

            if (_alCambiar is not null)
                await _alCambiar();

            CerrarSolicitado?.Invoke(this, EventArgs.Empty);
        });
    }

    private async void Eliminar_Click(object sender, RoutedEventArgs e)
    {
        if (_id is null)
            return;

        if (MessageBox.Show("¿Eliminar este vehículo?", "Confirmar eliminación",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await EjecutarAsync(async () =>
        {
            await _api.EliminarAsync(_id.Value);
            if (_alCambiar is not null)
                await _alCambiar();
            CerrarSolicitado?.Invoke(this, EventArgs.Empty);
        });
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => CerrarSolicitado?.Invoke(this, EventArgs.Empty);

    private Vehiculo? LeerFormulario(out string error)
    {
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(TextoMarca.Text) || string.IsNullOrWhiteSpace(TextoModelo.Text))
        {
            error = "La marca y el modelo son obligatorios.";
            return null;
        }

        if (!int.TryParse(TextoAno.Text, out var ano) || ano is < 1900 or > 2100)
        {
            error = "El año debe ser un número entre 1900 y 2100.";
            return null;
        }

        var textoPrecio = TextoPrecio.Text.Replace("€", "").Trim();
        if (!decimal.TryParse(textoPrecio, NumberStyles.Number, CultureInfo.CurrentCulture, out var precio) || precio < 0)
        {
            error = "El precio debe ser un número positivo (por ejemplo 18.990,50).";
            return null;
        }

        return new Vehiculo
        {
            Id = _id ?? 0,
            Marca = TextoMarca.Text.Trim(),
            Modelo = TextoModelo.Text.Trim(),
            Ano = ano,
            Precio = precio,
            Estado = ComboEstado.SelectedItem is EstadoVehiculo estado ? estado : EstadoVehiculo.Disponible,
            Descripcion = string.IsNullOrWhiteSpace(TextoDescripcion.Text) ? null : TextoDescripcion.Text.Trim()
        };
    }

    private async Task EjecutarAsync(Func<Task> operacion)
    {
        TextoError.Text = string.Empty;
        Progreso.Visibility = Visibility.Visible;
        BotonGuardar.IsEnabled = false;
        BotonEliminar.IsEnabled = false;
        try
        {
            await operacion();
        }
        catch (ExcepcionApi ex) when (!ex.SesionCaducada)
        {
            TextoError.Text = ex.Message;
        }
        catch (ExcepcionApi ex)
        {
            App.MostrarError(ex);
        }
        finally
        {
            Progreso.Visibility = Visibility.Collapsed;
            BotonGuardar.IsEnabled = true;
            BotonEliminar.IsEnabled = true;
        }
    }
}
