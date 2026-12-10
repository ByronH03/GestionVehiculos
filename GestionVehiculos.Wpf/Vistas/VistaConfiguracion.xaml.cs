using System.IO;
using System.Windows;
using System.Windows.Controls;
using GestionVehiculos.Cliente;
using GestionVehiculos.Dominio.Dtos;
using GestionVehiculos.Dominio.Modelos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace GestionVehiculos.Wpf.Vistas;

public partial class VistaConfiguracion : UserControl
{
    private readonly ClienteApiVehiculos _api = App.Servicios.GetRequiredService<ClienteApiVehiculos>();
    private bool _cargada;

    public VistaConfiguracion()
    {
        InitializeComponent();
        TextoRutaCsv.Text = Path.Combine(AppContext.BaseDirectory, "datos", "muestra_kaggle_car_features.csv");

        Loaded += async (_, _) =>
        {
            if (_cargada) return;
            _cargada = true;
            await EjecutarAsync("Leyendo configuración", async () => Mostrar(await _api.ObtenerConfiguracionAsync()));
        };
    }

    public event EventHandler? DatosCambiados;

    private void Mostrar(ConfiguracionRespuesta config)
    {
        ValorModo.Text = config.ModoActual == ModoPersistencia.Memoria
            ? "Memoria (DataSet, modo desconectado)"
            : "MySQL (Entity Framework Core, modo conectado)";
        ValorMySql.Text = config.MySqlDisponible ? "Disponible" : $"No disponible — {config.ErrorMySql}";
        ValorEnrutador.Text = config.Enrutador switch
        {
            "Hibrido" => "Híbrido (reglas primero, LLM como respaldo)",
            "Reglas" => "Solo reglas",
            "Llm" => "Solo LLM",
            var otro => otro
        };
        ValorLlm.Text = config.ModeloLlm;

        RadioMemoria.IsChecked = config.ModoActual == ModoPersistencia.Memoria;
        RadioMySql.IsChecked = config.ModoActual == ModoPersistencia.MySql;
        BotonImportarMySql.IsEnabled = config.MySqlDisponible;
        BotonMigrar.IsEnabled = config.MySqlDisponible;
    }

    private async void AplicarModo_Click(object sender, RoutedEventArgs e)
    {
        var modo = RadioMySql.IsChecked == true ? ModoPersistencia.MySql : ModoPersistencia.Memoria;
        await EjecutarAsync($"Cambiando a {modo}", async () =>
        {
            Mostrar(await _api.CambiarModoAsync(modo));
            Registrar($"✓ Ahora se usa {modo}.");
            DatosCambiados?.Invoke(this, EventArgs.Empty);
        });
    }

    private void Examinar_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Elige el CSV descargado de Kaggle",
            Filter = "Archivos CSV (*.csv)|*.csv|Todos los archivos (*.*)|*.*"
        };

        if (dialogo.ShowDialog() == true)
            TextoRutaCsv.Text = dialogo.FileName;
    }

    private async void ImportarMemoria_Click(object sender, RoutedEventArgs e) => await ImportarAsync(ModoPersistencia.Memoria);

    private async void ImportarMySql_Click(object sender, RoutedEventArgs e) => await ImportarAsync(ModoPersistencia.MySql);

    private async Task ImportarAsync(ModoPersistencia destino)
    {
        var ruta = TextoRutaCsv.Text.Trim().Trim('"');
        if (!File.Exists(ruta))
        {
            MessageBox.Show("No existe el archivo indicado.", "Importar", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await EjecutarAsync($"Importando {Path.GetFileName(ruta)} en {destino}", async () =>
        {
            var r = await _api.ImportarCsvAsync(ruta, destino);
            Registrar($"✓ {r.FilasLeidas} filas leídas, {r.Importados} importadas, {r.Descartados} descartadas. " +
                      $"Total en {r.Destino}: {r.TotalEnDestino}.");
            DatosCambiados?.Invoke(this, EventArgs.Empty);
        });
    }

    private async void Migrar_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Se copiarán TODOS los vehículos de Memoria a MySQL. ¿Continuar?", "Migrar",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await EjecutarAsync("Migrando Memoria → MySQL", async () =>
        {
            var r = await _api.MigrarMemoriaAMySqlAsync();
            Registrar($"✓ {r.Importados} vehículos copiados. Total en MySQL: {r.TotalEnDestino}.");
            DatosCambiados?.Invoke(this, EventArgs.Empty);
        });
    }

    private async Task EjecutarAsync(string descripcion, Func<Task> operacion)
    {
        Registrar($"{descripcion}...");
        Progreso.Visibility = Visibility.Visible;
        IsEnabled = false;
        try
        {
            await operacion();
        }
        catch (ExcepcionApi ex)
        {
            Registrar($"✗ {ex.Message}");
            App.MostrarError(ex);
        }
        finally
        {
            IsEnabled = true;
            Progreso.Visibility = Visibility.Collapsed;
        }
    }

    private void Registrar(string texto)
    {
        TextoRegistro.AppendText($"[{DateTime.Now:HH:mm:ss}] {texto}{Environment.NewLine}");
        TextoRegistro.ScrollToEnd();
    }
}
