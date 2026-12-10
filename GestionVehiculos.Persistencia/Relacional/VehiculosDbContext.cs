using GestionVehiculos.Dominio.Modelos;
using Microsoft.EntityFrameworkCore;

namespace GestionVehiculos.Persistencia.Relacional;

public class VehiculosDbContext : DbContext
{
    public VehiculosDbContext(DbContextOptions<VehiculosDbContext> opciones) : base(opciones)
    {
    }

    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vehiculo>(entidad =>
        {
            entidad.ToTable("vehiculos");

            entidad.Property(v => v.Precio).HasPrecision(12, 2);

            entidad.Property(v => v.Estado).HasConversion<string>().HasMaxLength(20);

            // Índice para que los filtros por marca sean rápidos.
            entidad.HasIndex(v => v.Marca);
        });
    }
}
