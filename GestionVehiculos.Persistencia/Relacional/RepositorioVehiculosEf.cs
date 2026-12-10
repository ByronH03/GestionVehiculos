using GestionVehiculos.Dominio.Consultas;
using GestionVehiculos.Dominio.Interfaces;
using GestionVehiculos.Dominio.Modelos;
using Microsoft.EntityFrameworkCore;

namespace GestionVehiculos.Persistencia.Relacional;

public sealed class RepositorioVehiculosEf : IVehiculoRepository
{
    private const int TamanoLoteImportacion = 1000;
    private readonly VehiculosDbContext _contexto;

    public RepositorioVehiculosEf(VehiculosDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<Vehiculo?> ObtenerPorIdAsync(int id) =>
        await _contexto.Vehiculos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);

    public async Task<IReadOnlyList<Vehiculo>> BuscarAsync(FiltroVehiculos filtro) =>
        await _contexto.Vehiculos.AsNoTracking()
            .AplicarFiltro(filtro)
            .OrderBy(v => v.Id)
            .ToListAsync();

    public async Task<PaginaResultado<Vehiculo>> BuscarPaginadoAsync(FiltroVehiculos filtro, int pagina, int tamanoPagina)
    {
        var consulta = _contexto.Vehiculos.AsNoTracking().AplicarFiltro(filtro);

        return new PaginaResultado<Vehiculo>
        {
            Total = await consulta.CountAsync(),
            Elementos = await consulta.Paginar(pagina, tamanoPagina).ToListAsync(),
            Pagina = pagina,
            TamanoPagina = tamanoPagina
        };
    }

    public async Task<IReadOnlyList<string>> ObtenerMarcasAsync() =>
        await _contexto.Vehiculos
            .Select(v => v.Marca)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync();

    public Task<int> ContarAsync() => _contexto.Vehiculos.CountAsync();

    public async Task<Vehiculo> CrearAsync(Vehiculo vehiculo)
    {
        vehiculo.Id = 0;
        _contexto.Vehiculos.Add(vehiculo);
        await _contexto.SaveChangesAsync();
        return vehiculo;
    }

    public async Task<bool> ActualizarAsync(Vehiculo vehiculo)
    {
        var existente = await _contexto.Vehiculos.FirstOrDefaultAsync(v => v.Id == vehiculo.Id);
        if (existente is null)
            return false;

        _contexto.Entry(existente).CurrentValues.SetValues(vehiculo);
        await _contexto.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var borrados = await _contexto.Vehiculos.Where(v => v.Id == id).ExecuteDeleteAsync();
        return borrados > 0;
    }

    public async Task<int> ImportarAsync(IEnumerable<Vehiculo> vehiculos)
    {
        var insertados = 0;

        foreach (var lote in vehiculos.Chunk(TamanoLoteImportacion))
        {
            foreach (var v in lote)
                v.Id = 0;

            _contexto.Vehiculos.AddRange(lote);
            await _contexto.SaveChangesAsync();
            _contexto.ChangeTracker.Clear();
            insertados += lote.Length;
        }

        return insertados;
    }
}
