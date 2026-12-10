using System.Windows;
using System.Windows.Controls;

namespace GestionVehiculos.Wpf.Mdi;

public class GestorMdi
{
    private const double Desplazamiento = 28;
    private readonly Canvas _escritorio;
    private int _ordenZ;
    private int _contadorPosicion;

    public GestorMdi(Canvas escritorio)
    {
        _escritorio = escritorio;
    }

    public IReadOnlyList<VentanaHijaMdi> Ventanas => _escritorio.Children.OfType<VentanaHijaMdi>().ToList();

    public VentanaHijaMdi Abrir(string titulo, FrameworkElement vista, double ancho, double alto)
    {
        var ventana = new VentanaHijaMdi(titulo, vista)
        {
            Width = Math.Min(ancho, Math.Max(320, _escritorio.ActualWidth - 20)),
            Height = Math.Min(alto, Math.Max(200, _escritorio.ActualHeight - 20))
        };

        var paso = _contadorPosicion++ % 8 * Desplazamiento;
        Canvas.SetLeft(ventana, 12 + paso);
        Canvas.SetTop(ventana, 12 + paso);

        ventana.Activada += (_, _) => Activar(ventana);
        ventana.CerrarSolicitado += (_, _) => Cerrar(ventana);

        _escritorio.Children.Add(ventana);
        Activar(ventana);
        return ventana;
    }

    public bool ActivarSiExiste<T>() where T : FrameworkElement
    {
        var existente = Ventanas.FirstOrDefault(v => v.Vista is T);
        if (existente is null)
            return false;

        Activar(existente);
        return true;
    }

    public IEnumerable<T> Vistas<T>() => Ventanas.Select(v => v.Vista).OfType<T>();

    public void Activar(VentanaHijaMdi ventana) => Panel.SetZIndex(ventana, ++_ordenZ);

    public void Cerrar(VentanaHijaMdi ventana) => _escritorio.Children.Remove(ventana);

    public void CerrarTodas()
    {
        foreach (var ventana in Ventanas)
            Cerrar(ventana);
    }

    public void Cascada()
    {
        var i = 0;
        foreach (var ventana in Ventanas.OrderBy(v => Panel.GetZIndex(v)))
        {
            Canvas.SetLeft(ventana, 12 + i * Desplazamiento);
            Canvas.SetTop(ventana, 12 + i * Desplazamiento);
            ventana.Width = Math.Max(ventana.MinWidth, _escritorio.ActualWidth * 0.65);
            ventana.Height = Math.Max(ventana.MinHeight, _escritorio.ActualHeight * 0.65);
            Activar(ventana);
            i++;
        }
    }

    public void Mosaico()
    {
        var ventanas = Ventanas;
        if (ventanas.Count == 0)
            return;

        var columnas = (int)Math.Ceiling(Math.Sqrt(ventanas.Count));
        var filas = (int)Math.Ceiling(ventanas.Count / (double)columnas);
        var ancho = _escritorio.ActualWidth / columnas;
        var alto = _escritorio.ActualHeight / filas;

        for (var i = 0; i < ventanas.Count; i++)
        {
            Canvas.SetLeft(ventanas[i], i % columnas * ancho);
            Canvas.SetTop(ventanas[i], i / columnas * alto);
            ventanas[i].Width = Math.Max(ventanas[i].MinWidth, ancho);
            ventanas[i].Height = Math.Max(ventanas[i].MinHeight, alto);
        }
    }
}
