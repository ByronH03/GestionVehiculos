namespace GestionVehiculos.Dominio.Modelos;

public class FiltroVehiculos
{
    public string? Texto { get; set; }
    public string? Marca { get; set; }
    public decimal? PrecioMinimo { get; set; }
    public decimal? PrecioMaximo { get; set; }
    public int? AnoMinimo { get; set; }
    public int? AnoMaximo { get; set; }
    public EstadoVehiculo? Estado { get; set; }
}
