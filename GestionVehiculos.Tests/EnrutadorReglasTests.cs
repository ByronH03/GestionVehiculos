using GestionVehiculos.Api.Mcp;

namespace GestionVehiculos.Tests;

public class EnrutadorReglasTests
{
    private static readonly string[] Marcas = ["Toyota", "BMW", "Land Rover", "Rover", "Mercedes-Benz"];

    private static DecisionEnrutador Decidir(string pregunta) =>
        EnrutadorReglas.Decidir(pregunta, Marcas) ?? throw new Xunit.Sdk.XunitException($"Ninguna regla para: {pregunta}");

    [Fact]
    public void MarcaYPrecioMaximo()
    {
        var d = Decidir("¿Cuántos Toyota hay de menos de 30.000 euros?");
        Assert.Equal("contar_vehiculos", d.Herramienta);
        Assert.Equal("Toyota", d.Argumentos["marca"]);
        Assert.Equal(30000m, d.Argumentos["precioMaximo"]);
    }

    [Fact]
    public void AnoDesdeYPrecioMinimoConK()
    {
        var d = Decidir("coches desde 2017 de más de 40k");
        Assert.Equal("buscar_vehiculos", d.Herramienta);
        Assert.Equal(2017, d.Argumentos["anoMinimo"]);
        Assert.Equal(40000m, d.Argumentos["precioMinimo"]);
    }

    [Fact]
    public void AnoExacto()
    {
        var d = Decidir("muéstrame los BMW del 2015");
        Assert.Equal("BMW", d.Argumentos["marca"]);
        Assert.Equal(2015, d.Argumentos["anoMinimo"]);
        Assert.Equal(2015, d.Argumentos["anoMaximo"]);
    }

    [Fact]
    public void PrecioConMil()
    {
        var d = Decidir("vehículos hasta 25 mil euros");
        Assert.Equal(25000m, d.Argumentos["precioMaximo"]);
        Assert.False(d.Argumentos.ContainsKey("anoMaximo"));
    }

    [Fact]
    public void MarcaCompuestaTienePrioridad()
    {
        var d = Decidir("lista los Land Rover disponibles");
        Assert.Equal("Land Rover", d.Argumentos["marca"]);
        Assert.Equal("Disponible", d.Argumentos["estado"]);
    }

    [Theory]
    [InlineData("¿qué marcas hay?", "listar_marcas")]
    [InlineData("vehículo con id 42", "obtener_vehiculo")]
    [InlineData("precio medio de los BMW", "estadisticas_precios")]
    [InlineData("¿cuántos vehículos vendidos hay?", "contar_vehiculos")]
    [InlineData("coches en el taller", "buscar_vehiculos")]
    public void Intenciones(string pregunta, string herramientaEsperada)
    {
        Assert.Equal(herramientaEsperada, Decidir(pregunta).Herramienta);
    }

    [Fact]
    public void TipoDeVehiculoSeTraduceAlIngles()
    {
        var d = Decidir("el coche eléctrico más caro");
        Assert.Equal("estadisticas_precios", d.Herramienta);
        Assert.Equal("electric", d.Argumentos["texto"]);
    }

    [Fact]
    public void InterpretaJsonConPensamientoDeModeloLocal()
    {
        var d = EnrutadorLlm.Interpretar("""<think>El usuario quiere {algo}</think>{"herramienta":"listar_marcas","argumentos":{}}""");
        Assert.Equal("listar_marcas", d?.Herramienta);
    }

    [Fact]
    public void SinReglaDevuelveNull()
    {
        Assert.Null(EnrutadorReglas.Decidir("hola, ¿qué tal?", Marcas));
    }

    [Fact]
    public void InterpretaJsonDelLlm()
    {
        var d = EnrutadorLlm.Interpretar("""Claro: {"herramienta":"buscar_vehiculos","argumentos":{"marca":"BMW","precioMaximo":30000}}""");
        Assert.NotNull(d);
        Assert.Equal("buscar_vehiculos", d.Herramienta);
        Assert.Equal("BMW", d.Argumentos["marca"]);
        Assert.Equal(30000m, Convert.ToDecimal(d.Argumentos["precioMaximo"]));
    }
}
