namespace GestionVehiculos.Dominio.Modelos;

public class PaginaResultado<T>
{
    public IReadOnlyList<T> Elementos { get; set; } = [];
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }

    public int TotalPaginas => TamanoPagina <= 0 ? 0 : (int)Math.Ceiling(Total / (double)TamanoPagina);
}
