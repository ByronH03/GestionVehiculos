using GestionVehiculos.Dominio.Modelos;

namespace GestionVehiculos.Dominio.Interfaces;

public interface IVehiculoRepository
{
    Task<Vehiculo?> ObtenerPorIdAsync(int id);

    Task<IReadOnlyList<Vehiculo>> BuscarAsync(FiltroVehiculos filtro);

    Task<PaginaResultado<Vehiculo>> BuscarPaginadoAsync(FiltroVehiculos filtro, int pagina, int tamanoPagina);

    Task<IReadOnlyList<string>> ObtenerMarcasAsync();

    Task<Vehiculo> CrearAsync(Vehiculo vehiculo);

    Task<bool> ActualizarAsync(Vehiculo vehiculo);

    Task<bool> EliminarAsync(int id);

    Task<int> ImportarAsync(IEnumerable<Vehiculo> vehiculos);

    Task<int> ContarAsync();
}
