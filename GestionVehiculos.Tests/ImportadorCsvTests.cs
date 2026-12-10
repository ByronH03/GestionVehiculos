using System.Text;
using GestionVehiculos.Api.Seguridad;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia.Importacion;

namespace GestionVehiculos.Tests;

public class ImportadorCsvTests
{
    private static Task<ResultadoLecturaCsv> Leer(string csv) =>
        ImportadorCsvVehiculos.LeerAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

    [Fact]
    public async Task LeeElFormatoDeKaggleConComillas()
    {
        const string csv = """
            Make,Model,Year,Engine HP,Market Category,MSRP
            BMW,M4,2017,425,"Factory Tuner,Luxury,High-Performance",65700
            Ford,Fiesta,2015,120,N/A,14455
            Plymouth,Roto,abc,95,N/A,2000
            """;

        var r = await Leer(csv);

        Assert.Equal(3, r.FilasLeidas);
        Assert.Equal(1, r.FilasDescartadas);
        var bmw = r.Vehiculos[0];
        Assert.Equal("BMW", bmw.Marca);
        Assert.Equal(2017, bmw.Ano);
        Assert.Equal(65700m, bmw.Precio);
        Assert.Equal(EstadoVehiculo.Disponible, bmw.Estado);
        Assert.Contains("Market Category: Factory Tuner,Luxury,High-Performance", bmw.Descripcion);
    }

    [Fact]
    public async Task LaDescripcionIncluyeElTipoDeVehiculoDelDatasetCompleto()
    {
        const string csv = """
            Make,Model,Year,Engine Fuel Type,Engine HP,Engine Cylinders,Transmission Type,Driven_Wheels,Number of Doors,Market Category,Vehicle Size,Vehicle Style,highway MPG,city mpg,Popularity,MSRP
            Honda,CR-V,2016,regular unleaded,185,4,AUTOMATIC,front wheel drive,4,Crossover,Compact,4dr SUV,31,26,2202,23745
            """;

        var v = Assert.Single((await Leer(csv)).Vehiculos);
        Assert.Contains("Market Category: Crossover", v.Descripcion);
        Assert.Contains("Vehicle Style: 4dr SUV", v.Descripcion);
    }

    [Fact]
    public async Task AceptaColumnasEnEspanolYPuntoYComa()
    {
        const string csv = """
            marca;modelo;año;precio;estado
            Seat;León;2021;18990;vendido
            """;

        var v = Assert.Single((await Leer(csv)).Vehiculos);
        Assert.Equal("León", v.Modelo);
        Assert.Equal(EstadoVehiculo.Vendido, v.Estado);
    }

    [Fact]
    public async Task ElCsvDeExcelEnEspanolLeeBienLosDecimales()
    {
        var r = await Leer("Marca;Modelo;Año;Precio\nSeat;Ibiza;2020;18990,50\nSeat;León;2021;24.500,00");

        Assert.Equal(18990.50m, r.Vehiculos[0].Precio);
        Assert.Equal(24500m, r.Vehiculos[1].Precio);
    }

    [Fact]
    public async Task SinColumnasObligatoriasLanzaError()
    {
        await Assert.ThrowsAsync<FormatException>(() => Leer("a,b,c\n1,2,3"));
    }

    [Fact]
    public void HashDeClaves()
    {
        var hash = ServicioClaves.CrearHash("una-clave-de-prueba");
        Assert.True(ServicioClaves.Verificar("una-clave-de-prueba", hash));
        Assert.False(ServicioClaves.Verificar("otra", hash));
        Assert.False(ServicioClaves.Verificar("x", "formato-invalido"));
    }
}
