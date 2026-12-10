using System.ComponentModel.DataAnnotations;

namespace GestionVehiculos.Dominio.Modelos;

public class Vehiculo
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Marca { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Modelo { get; set; } = string.Empty;

    [Range(1900, 2100)]
    public int Ano { get; set; }

    [Range(0, 10_000_000)]
    public decimal Precio { get; set; }

    public EstadoVehiculo Estado { get; set; } = EstadoVehiculo.Disponible;

    [MaxLength(500)]
    public string? Descripcion { get; set; }

    public override string ToString() =>
        $"[{Id}] {Marca} {Modelo} ({Ano}) - {Precio:N2} € - {Estado}";
}
