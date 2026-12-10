using GestionVehiculos.Dominio.Modelos;

namespace GestionVehiculos.Dominio.Consultas;

public static class FiltrosVehiculosLinq
{
    public static IQueryable<Vehiculo> AplicarFiltro(this IQueryable<Vehiculo> consulta, FiltroVehiculos? filtro)
    {
        if (filtro is null)
            return consulta;

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var texto = filtro.Texto.Trim().ToLower();
            consulta = consulta.Where(v =>
                v.Marca.ToLower().Contains(texto) ||
                v.Modelo.ToLower().Contains(texto) ||
                (v.Descripcion != null && v.Descripcion.ToLower().Contains(texto)));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Marca))
        {
            var marca = filtro.Marca.Trim().ToLower();
            consulta = consulta.Where(v => v.Marca.ToLower() == marca);
        }

        if (filtro.PrecioMinimo is decimal minimo)
            consulta = consulta.Where(v => v.Precio >= minimo);

        if (filtro.PrecioMaximo is decimal maximo)
            consulta = consulta.Where(v => v.Precio <= maximo);

        if (filtro.AnoMinimo is int anoMinimo)
            consulta = consulta.Where(v => v.Ano >= anoMinimo);

        if (filtro.AnoMaximo is int anoMaximo)
            consulta = consulta.Where(v => v.Ano <= anoMaximo);

        if (filtro.Estado is EstadoVehiculo estado)
            consulta = consulta.Where(v => v.Estado == estado);

        return consulta;
    }

    public static IQueryable<Vehiculo> Paginar(this IQueryable<Vehiculo> consulta, int pagina, int tamanoPagina) =>
        consulta.OrderBy(v => v.Id)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);
}
