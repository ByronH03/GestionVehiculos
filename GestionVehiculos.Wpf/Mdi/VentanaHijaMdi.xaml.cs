using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace GestionVehiculos.Wpf.Mdi;

public partial class VentanaHijaMdi : UserControl
{
    private Point _puntoAgarre;
    private bool _arrastrando;
    private Rect? _posicionAntesDeMaximizar;

    public VentanaHijaMdi(string titulo, FrameworkElement contenido)
    {
        InitializeComponent();
        Titulo = titulo;
        PresentadorContenido.Content = contenido;

        // Al hacer clic en cualquier parte, la ventana pasa al frente.
        PreviewMouseDown += (_, _) => Activada?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Activada;
    public event EventHandler? CerrarSolicitado;

    public string Titulo
    {
        get => TextoTitulo.Text;
        set => TextoTitulo.Text = value;
    }

    public object? Vista => PresentadorContenido.Content;

    private Canvas? Escritorio => Parent as Canvas;

    private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            AlternarMaximizado();
            return;
        }

        _arrastrando = true;
        _puntoAgarre = e.GetPosition(this);
        BarraTitulo.CaptureMouse();
    }

    private void BarraTitulo_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_arrastrando || Escritorio is null)
            return;

        var posicion = e.GetPosition(Escritorio);
        Canvas.SetLeft(this, Math.Max(0, posicion.X - _puntoAgarre.X));
        Canvas.SetTop(this, Math.Max(0, posicion.Y - _puntoAgarre.Y));
    }

    private void BarraTitulo_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _arrastrando = false;
        BarraTitulo.ReleaseMouseCapture();
    }

    private void Redimensionar_DragDelta(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
    }

    private void Maximizar_Click(object sender, RoutedEventArgs e) => AlternarMaximizado();

    public void AlternarMaximizado()
    {
        if (Escritorio is null)
            return;

        if (_posicionAntesDeMaximizar is Rect anterior)
        {
            Canvas.SetLeft(this, anterior.X);
            Canvas.SetTop(this, anterior.Y);
            Width = anterior.Width;
            Height = anterior.Height;
            _posicionAntesDeMaximizar = null;
        }
        else
        {
            _posicionAntesDeMaximizar = new Rect(Canvas.GetLeft(this), Canvas.GetTop(this), Width, Height);
            Canvas.SetLeft(this, 0);
            Canvas.SetTop(this, 0);
            Width = Escritorio.ActualWidth;
            Height = Escritorio.ActualHeight;
        }
    }

    private void Cerrar_Click(object sender, RoutedEventArgs e) => CerrarSolicitado?.Invoke(this, EventArgs.Empty);
}
