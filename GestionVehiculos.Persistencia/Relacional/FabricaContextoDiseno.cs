using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GestionVehiculos.Persistencia.Relacional;

public class FabricaContextoDiseno : IDesignTimeDbContextFactory<VehiculosDbContext>
{
    public VehiculosDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<VehiculosDbContext>()
            .UseMySql("Server=localhost;Port=3306;Database=gestion_vehiculos;User=root;",
                      new MySqlServerVersion(new Version(8, 0, 36)))
            .Options;

        return new VehiculosDbContext(opciones);
    }
}
