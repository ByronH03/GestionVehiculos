using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using GestionVehiculos.Cliente;
using GestionVehiculos.Wpf.Ventanas;
using Microsoft.Extensions.Hosting;

namespace GestionVehiculos.Wpf;

public partial class App : Application
{
    private IHost? _host;

    public static IServiceProvider Servicios { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var cultura = new CultureInfo("es-ES");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = e.Args,
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.Services.AddClienteApi(builder.Configuration);

        _host = builder.Build();
        Servicios = _host.Services;

        DispatcherUnhandledException += (_, args) =>
        {
            MostrarError(args.Exception);
            args.Handled = true;
        };

        MostrarLogin();
    }

    public static void MostrarLogin()
    {
        var login = new VentanaLogin();
        if (login.ShowDialog() == true)
        {
            var principal = new VentanaPrincipal();
            Current.MainWindow = principal;
            principal.Show();
        }
        else
        {
            Current.Shutdown();
        }
    }

    public static void MostrarError(Exception ex)
    {
        if (ex is ExcepcionApi { SesionCaducada: true } && Current.MainWindow is VentanaPrincipal principal)
        {
            if (principal.CerrandoSesion)
                return;

            MessageBox.Show(ex.Message, "Sesión caducada", MessageBoxButton.OK, MessageBoxImage.Warning);
            principal.CerrarSesion();
            return;
        }

        MessageBox.Show(ex.Message, "Gestión de Vehículos", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }
}
