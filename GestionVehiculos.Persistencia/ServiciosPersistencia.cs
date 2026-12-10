using GestionVehiculos.Dominio.Interfaces;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia.Configuracion;
using GestionVehiculos.Persistencia.Memoria;
using GestionVehiculos.Persistencia.Relacional;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Persistencia;

public static class ServiciosPersistencia
{
    public static IServiceCollection AddPersistenciaVehiculos(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.Configure<PersistenciaOpciones>(configuracion.GetSection(PersistenciaOpciones.Seccion));

        servicios.AddSingleton<EstadoPersistencia>();

        servicios.AddDbContext<VehiculosDbContext>((proveedor, opcionesEf) =>
        {
            var opciones = proveedor.GetRequiredService<IOptions<PersistenciaOpciones>>().Value;
            opcionesEf.UseMySql(
                opciones.ObtenerCadenaConexionCompleta(),
                new MySqlServerVersion(Version.Parse(opciones.VersionMySql)));
        });

        servicios.AddKeyedSingleton<IVehiculoRepository, RepositorioVehiculosDataSet>(ModoPersistencia.Memoria);
        servicios.AddKeyedScoped<IVehiculoRepository, RepositorioVehiculosEf>(ModoPersistencia.MySql);

        servicios.AddScoped<ProveedorRepositorios>();

        servicios.AddScoped<IVehiculoRepository>(proveedor =>
            proveedor.GetRequiredService<ProveedorRepositorios>().Actual);

        return servicios;
    }

    public static async Task InicializarMySqlAsync(IServiceProvider servicios, ILogger logger, CancellationToken cancelacion = default)
    {
        var estado = servicios.GetRequiredService<EstadoPersistencia>();
        var opciones = servicios.GetRequiredService<IOptions<PersistenciaOpciones>>().Value;

        if (string.IsNullOrWhiteSpace(opciones.CadenaConexionMySql))
        {
            estado.MySqlDisponible = false;
            estado.ErrorMySql = "No hay cadena de conexión a MySQL en la configuración.";
        }
        else
        {
            try
            {
                using var ambito = servicios.CreateScope();
                var contexto = ambito.ServiceProvider.GetRequiredService<VehiculosDbContext>();

                using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
                limite.CancelAfter(TimeSpan.FromSeconds(20));

                await contexto.Database.MigrateAsync(limite.Token);

                estado.MySqlDisponible = true;
                estado.ErrorMySql = null;
                logger.LogInformation("MySQL disponible: migraciones aplicadas.");
            }
            catch (Exception ex)
            {
                estado.MySqlDisponible = false;
                estado.ErrorMySql = ex.GetBaseException().Message;
                logger.LogWarning("MySQL no disponible: {Error}", estado.ErrorMySql);
            }
        }

        if (estado.ModoActual == ModoPersistencia.MySql && !estado.MySqlDisponible)
        {
            logger.LogWarning("El modo inicial era MySql pero no hay conexión: se usará Memoria.");
            estado.CambiarModo(ModoPersistencia.Memoria);
        }
    }
}
