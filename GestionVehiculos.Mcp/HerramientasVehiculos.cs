using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using GestionVehiculos.Dominio.Dtos;
using GestionVehiculos.Dominio.Interfaces;
using GestionVehiculos.Dominio.Modelos;
using ModelContextProtocol.Server;

namespace GestionVehiculos.Mcp;

[McpServerToolType]
public static class HerramientasVehiculos
{
    private const int LimiteMaximo = 50;

    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [McpServerTool(Name = "buscar_vehiculos")]
    [Description("Busca vehículos con filtros opcionales (marca, rango de precio, rango de años, estado o texto libre). " +
                 "Devuelve el total encontrado y una lista limitada de vehículos.")]
    public static async Task<string> BuscarVehiculos(
        IVehiculoRepository repositorio,
        [Description("Marca exacta, por ejemplo 'Toyota'")] string? marca = null,
        [Description("Precio mínimo en euros")] decimal? precioMinimo = null,
        [Description("Precio máximo en euros")] decimal? precioMaximo = null,
        [Description("Año de fabricación mínimo")] int? anoMinimo = null,
        [Description("Año de fabricación máximo")] int? anoMaximo = null,
        [Description("Estado: Disponible, Reservado, Vendido o EnTaller")] string? estado = null,
        [Description("Texto libre a buscar en marca, modelo o descripción")] string? texto = null,
        [Description("Número máximo de vehículos a devolver (1-50)")] int limite = 20)
    {
        var filtro = CrearFiltro(marca, precioMinimo, precioMaximo, anoMinimo, anoMaximo, estado, texto);
        var pagina = await repositorio.BuscarPaginadoAsync(filtro, 1, Math.Clamp(limite, 1, LimiteMaximo));

        return Serializar(new ResultadoHerramienta
        {
            Texto = $"Encontrados {pagina.Total} vehículos{Describir(filtro)}. Se muestran {pagina.Elementos.Count}.",
            Total = pagina.Total,
            Vehiculos = pagina.Elementos.ToList()
        });
    }

    [McpServerTool(Name = "contar_vehiculos")]
    [Description("Cuenta cuántos vehículos cumplen unos filtros opcionales (marca, precio, año, estado).")]
    public static async Task<string> ContarVehiculos(
        IVehiculoRepository repositorio,
        [Description("Marca exacta, por ejemplo 'Toyota'")] string? marca = null,
        [Description("Precio mínimo en euros")] decimal? precioMinimo = null,
        [Description("Precio máximo en euros")] decimal? precioMaximo = null,
        [Description("Año de fabricación mínimo")] int? anoMinimo = null,
        [Description("Año de fabricación máximo")] int? anoMaximo = null,
        [Description("Estado: Disponible, Reservado, Vendido o EnTaller")] string? estado = null)
    {
        var filtro = CrearFiltro(marca, precioMinimo, precioMaximo, anoMinimo, anoMaximo, estado, null);
        var pagina = await repositorio.BuscarPaginadoAsync(filtro, 1, 1);

        return Serializar(new ResultadoHerramienta
        {
            Texto = $"Hay {pagina.Total} vehículos{Describir(filtro)}.",
            Total = pagina.Total
        });
    }

    [McpServerTool(Name = "obtener_vehiculo")]
    [Description("Devuelve los datos de un vehículo a partir de su Id.")]
    public static async Task<string> ObtenerVehiculo(
        IVehiculoRepository repositorio,
        [Description("Id del vehículo")] int id)
    {
        var vehiculo = await repositorio.ObtenerPorIdAsync(id);

        return Serializar(vehiculo is null
            ? new ResultadoHerramienta { Texto = $"No existe ningún vehículo con Id {id}.", Total = 0 }
            : new ResultadoHerramienta { Texto = $"Vehículo {id}: {vehiculo}", Total = 1, Vehiculos = [vehiculo] });
    }

    [McpServerTool(Name = "listar_marcas")]
    [Description("Lista todas las marcas de vehículos que existen en los datos.")]
    public static async Task<string> ListarMarcas(IVehiculoRepository repositorio)
    {
        var marcas = await repositorio.ObtenerMarcasAsync();

        return Serializar(new ResultadoHerramienta
        {
            Texto = $"Hay {marcas.Count} marcas distintas.",
            Total = marcas.Count,
            Marcas = marcas.ToList()
        });
    }

    [McpServerTool(Name = "estadisticas_precios")]
    [Description("Calcula el precio medio, mínimo y máximo de los vehículos que cumplen unos filtros opcionales, " +
                 "y devuelve el vehículo más barato y el más caro.")]
    public static async Task<string> EstadisticasPrecios(
        IVehiculoRepository repositorio,
        [Description("Marca exacta, por ejemplo 'BMW'")] string? marca = null,
        [Description("Estado: Disponible, Reservado, Vendido o EnTaller")] string? estado = null,
        [Description("Año de fabricación mínimo")] int? anoMinimo = null,
        [Description("Año de fabricación máximo")] int? anoMaximo = null,
        [Description("Texto a buscar en marca, modelo o descripción (en inglés, p. ej. 'electric' o 'SUV')")] string? texto = null)
    {
        var filtro = CrearFiltro(marca, null, null, anoMinimo, anoMaximo, estado, texto);
        var vehiculos = await repositorio.BuscarAsync(filtro);

        if (vehiculos.Count == 0)
            return Serializar(new ResultadoHerramienta { Texto = $"No hay vehículos{Describir(filtro)}.", Total = 0 });

        var media = vehiculos.Average(v => v.Precio);
        var masBarato = vehiculos.MinBy(v => v.Precio)!;
        var masCaro = vehiculos.MaxBy(v => v.Precio)!;

        return Serializar(new ResultadoHerramienta
        {
            Texto = $"{vehiculos.Count} vehículos{Describir(filtro)}. Precio medio: {media:N2} €. " +
                    $"Mínimo: {masBarato.Precio:N2} € ({masBarato.Marca} {masBarato.Modelo}). " +
                    $"Máximo: {masCaro.Precio:N2} € ({masCaro.Marca} {masCaro.Modelo}).",
            Total = vehiculos.Count,
            Vehiculos = [masBarato, masCaro]
        });
    }

    private static FiltroVehiculos CrearFiltro(string? marca, decimal? precioMinimo, decimal? precioMaximo,
        int? anoMinimo, int? anoMaximo, string? estado, string? texto) => new()
    {
        Marca = string.IsNullOrWhiteSpace(marca) ? null : marca,
        PrecioMinimo = precioMinimo,
        PrecioMaximo = precioMaximo,
        AnoMinimo = anoMinimo,
        AnoMaximo = anoMaximo,
        Estado = LeerEstado(estado),
        Texto = string.IsNullOrWhiteSpace(texto) ? null : texto
    };

    private static EstadoVehiculo? LeerEstado(string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return null;

        return Enum.TryParse<EstadoVehiculo>(estado.Replace(" ", ""), ignoreCase: true, out var valor)
            ? valor
            : throw new ArgumentException($"Estado no válido: '{estado}'. Usa Disponible, Reservado, Vendido o EnTaller.");
    }

    private static string Describir(FiltroVehiculos f)
    {
        var partes = new List<string>();
        if (f.Marca is not null) partes.Add($"de la marca {f.Marca}");
        if (f.Estado is not null) partes.Add($"en estado {f.Estado}");
        if (f.PrecioMinimo is not null) partes.Add($"desde {f.PrecioMinimo:N0} €");
        if (f.PrecioMaximo is not null) partes.Add($"de hasta {f.PrecioMaximo:N0} €");
        if (f.AnoMinimo is not null && f.AnoMinimo == f.AnoMaximo) partes.Add($"del año {f.AnoMinimo}");
        else
        {
            if (f.AnoMinimo is not null) partes.Add($"desde el año {f.AnoMinimo}");
            if (f.AnoMaximo is not null) partes.Add($"hasta el año {f.AnoMaximo}");
        }
        if (f.Texto is not null) partes.Add($"que contienen «{f.Texto}»");

        return partes.Count == 0 ? "" : " " + string.Join(", ", partes);
    }

    private static string Serializar(ResultadoHerramienta resultado) =>
        JsonSerializer.Serialize(resultado, OpcionesJson);
}
