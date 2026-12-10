using System.Windows;
using GestionVehiculos.Cliente;
using Microsoft.Extensions.DependencyInjection;

namespace GestionVehiculos.Wpf.Ventanas;

public partial class VentanaLogin : Window
{
    private readonly ClienteApiVehiculos _api = App.Servicios.GetRequiredService<ClienteApiVehiculos>();

    public VentanaLogin()
    {
        InitializeComponent();
        TextoApi.Text = $"API: {_api.UrlBase}";
        Loaded += (_, _) => TextoUsuario.Focus();
    }

    private async void Entrar_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TextoUsuario.Text) || TextoClave.Password.Length == 0)
        {
            TextoError.Text = "Escribe el usuario y la contraseña.";
            return;
        }

        Ocupado(true);
        try
        {
            await _api.LoginAsync(TextoUsuario.Text.Trim(), TextoClave.Password);
            DialogResult = true;
        }
        catch (ExcepcionApi ex)
        {
            TextoError.Text = ex.Message;
            TextoClave.Clear();
            TextoClave.Focus();
        }
        finally
        {
            Ocupado(false);
        }
    }

    private void Ocupado(bool ocupado)
    {
        BotonEntrar.IsEnabled = !ocupado;
        Progreso.Visibility = ocupado ? Visibility.Visible : Visibility.Collapsed;
        if (ocupado)
            TextoError.Text = string.Empty;
    }

    private void Salir_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
