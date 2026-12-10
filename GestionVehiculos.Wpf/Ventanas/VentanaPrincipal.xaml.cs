using System.Windows;
using System.Windows.Threading;
using GestionVehiculos.Cliente;
using GestionVehiculos.Wpf.Mdi;
using GestionVehiculos.Wpf.Vistas;
using Microsoft.Extensions.DependencyInjection;

namespace GestionVehiculos.Wpf.Ventanas;

public partial class VentanaPrincipal : Window
{
    private readonly ClienteApiVehiculos _api = App.Servicios.GetRequiredService<ClienteApiVehiculos>();
    private readonly GestorMdi _mdi;
    private readonly DispatcherTimer _temporizador = new() { Interval = TimeSpan.FromSeconds(30) };

    public VentanaPrincipal()
    {
        InitializeComponent();
        _mdi = new GestorMdi(Escritorio);
        _temporizador.Tick += (_, _) => ActualizarBarraEstado();
    }

    public bool CerrandoSesion { get; private set; }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ActualizarBarraEstado();
        _temporizador.Start();
        AbrirVehiculos();
        await ActualizarModoAsync();
    }

    public async Task ActualizarModoAsync()
    {
        try
        {
            var config = await _api.ObtenerConfiguracionAsync();
            EstadoModo.Content = $"Persistencia: {config.ModoActual}  ·  Enrutador MCP: {config.Enrutador}";
        }
        catch (ExcepcionApi ex)
        {
            App.MostrarError(ex);
        }
    }

    private void ActualizarBarraEstado()
    {
        var sesion = _api.Sesion;
        EstadoUsuario.Content = sesion is null
            ? "Sesión caducada"
            : $"Usuario: {sesion.Usuario}  ·  token válido hasta las {sesion.ExpiraUtc.ToLocalTime():HH:mm}";
        EstadoApi.Content = $"API: {_api.UrlBase}";
    }

    private void AbrirVehiculos()
    {
        if (!_mdi.ActivarSiExiste<VistaMaestroVehiculos>())
            _mdi.Abrir("Vehículos · Listado (Master)", new VistaMaestroVehiculos(_mdi), 920, 560);
    }

    private void AbrirVehiculos_Click(object sender, RoutedEventArgs e) => AbrirVehiculos();

    private void NuevoVehiculo_Click(object sender, RoutedEventArgs e) =>
        VistaDetalleVehiculo.Abrir(_mdi, null, RefrescarListadosAsync);

    private void AbrirConfiguracion_Click(object sender, RoutedEventArgs e)
    {
        if (_mdi.ActivarSiExiste<VistaConfiguracion>())
            return;

        var vista = new VistaConfiguracion();
        vista.DatosCambiados += async (_, _) =>
        {
            await ActualizarModoAsync();
            await RefrescarListadosAsync();
        };
        _mdi.Abrir("Configuración e importación", vista, 680, 600);
    }

    private void AbrirMcp_Click(object sender, RoutedEventArgs e)
    {
        if (!_mdi.ActivarSiExiste<VistaConsultaMcp>())
            _mdi.Abrir("Consultas en lenguaje natural (MCP)", new VistaConsultaMcp(), 880, 560);
    }

    private async Task RefrescarListadosAsync()
    {
        foreach (var listado in _mdi.Vistas<VistaMaestroVehiculos>().ToList())
            await listado.RecargarAsync();
    }

    private void Cascada_Click(object sender, RoutedEventArgs e) => _mdi.Cascada();
    private void Mosaico_Click(object sender, RoutedEventArgs e) => _mdi.Mosaico();
    private void CerrarTodas_Click(object sender, RoutedEventArgs e) => _mdi.CerrarTodas();

    private void CerrarSesion_Click(object sender, RoutedEventArgs e) => CerrarSesion();

    public void CerrarSesion()
    {
        if (CerrandoSesion)
            return;

        CerrandoSesion = true;
        _api.CerrarSesion();
        Close();
        App.MostrarLogin();
    }

    private void Salir_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closed(object? sender, EventArgs e)
    {
        _temporizador.Stop();
        if (!CerrandoSesion)
            Application.Current.Shutdown();
    }
}
