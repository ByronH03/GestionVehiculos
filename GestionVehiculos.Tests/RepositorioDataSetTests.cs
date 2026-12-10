using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia.Configuracion;
using GestionVehiculos.Persistencia.Memoria;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Tests;

public class RepositorioDataSetTests
{
    private static RepositorioVehiculosDataSet CrearRepositorio(string? rutaXml = null) =>
        new(Options.Create(new PersistenciaOpciones { ArchivoXml = rutaXml }));

    private static Vehiculo Coche(string marca, string modelo, int ano, decimal precio,
        EstadoVehiculo estado = EstadoVehiculo.Disponible) =>
        new() { Marca = marca, Modelo = modelo, Ano = ano, Precio = precio, Estado = estado };

    [Fact]
    public async Task CrudCompleto()
    {
        var repo = CrearRepositorio();

        var creado = await repo.CrearAsync(Coche("Seat", "Ibiza", 2020, 14000));
        Assert.Equal(1, creado.Id);

        creado.Precio = 13000;
        creado.Estado = EstadoVehiculo.Reservado;
        Assert.True(await repo.ActualizarAsync(creado));

        var leido = await repo.ObtenerPorIdAsync(creado.Id);
        Assert.NotNull(leido);
        Assert.Equal(13000, leido.Precio);
        Assert.Equal(EstadoVehiculo.Reservado, leido.Estado);

        Assert.True(await repo.EliminarAsync(creado.Id));
        Assert.Null(await repo.ObtenerPorIdAsync(creado.Id));
        Assert.False(await repo.EliminarAsync(999));
    }

    [Fact]
    public async Task FiltrosYPaginacionConLinq()
    {
        var repo = CrearRepositorio();
        await repo.ImportarAsync(
        [
            Coche("Toyota", "Corolla", 2017, 18500),
            Coche("Toyota", "Land Cruiser", 2017, 84325),
            Coche("BMW", "M4", 2017, 65700, EstadoVehiculo.Vendido),
            Coche("Ford", "Fiesta", 2015, 14455)
        ]);

        var toyotasBaratos = await repo.BuscarAsync(new FiltroVehiculos { Marca = "toyota", PrecioMaximo = 30000 });
        Assert.Single(toyotasBaratos);

        var vendidos = await repo.BuscarAsync(new FiltroVehiculos { Estado = EstadoVehiculo.Vendido });
        Assert.Equal("M4", Assert.Single(vendidos).Modelo);

        var texto = await repo.BuscarAsync(new FiltroVehiculos { Texto = "cruiser" });
        Assert.Single(texto);

        var pagina = await repo.BuscarPaginadoAsync(new FiltroVehiculos(), pagina: 2, tamanoPagina: 3);
        Assert.Equal(4, pagina.Total);
        Assert.Equal(2, pagina.TotalPaginas);
        Assert.Single(pagina.Elementos);

        Assert.Equal(["BMW", "Ford", "Toyota"], await repo.ObtenerMarcasAsync());
    }

    [Fact]
    public async Task OtroProcesoVeLosCambiosPorElXml()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"gv-test-{Guid.NewGuid():N}.xml");
        try
        {
            var api = CrearRepositorio(ruta);
            var servidorMcp = CrearRepositorio(ruta);

            await api.CrearAsync(Coche("Kia", "Rio", 2017, 14165));

            Assert.Equal(1, await servidorMcp.ContarAsync());
            var siguiente = await servidorMcp.CrearAsync(Coche("Kia", "Ceed", 2019, 19000));
            Assert.Equal(2, siguiente.Id);

            Assert.True(await api.EliminarAsync(1));
            Assert.Null(await servidorMcp.ObtenerPorIdAsync(1));
            Assert.Equal(1, await servidorMcp.ContarAsync());
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
