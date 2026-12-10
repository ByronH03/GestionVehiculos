using GestionVehiculos.Dominio.Interfaces;
using GestionVehiculos.Dominio.Modelos;
using Microsoft.Extensions.DependencyInjection;

namespace GestionVehiculos.Persistencia;

public class ProveedorRepositorios
{
    private readonly IServiceProvider _servicios;
    private readonly EstadoPersistencia _estado;

    public ProveedorRepositorios(IServiceProvider servicios, EstadoPersistencia estado)
    {
        _servicios = servicios;
        _estado = estado;
    }

    public IVehiculoRepository Actual => Obtener(_estado.ModoActual);

    public IVehiculoRepository Obtener(ModoPersistencia modo) =>
        _servicios.GetRequiredKeyedService<IVehiculoRepository>(modo);
}
