using System.Data;
using GestionVehiculos.Dominio.Consultas;
using GestionVehiculos.Dominio.Interfaces;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia.Configuracion;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Persistencia.Memoria;

public sealed class RepositorioVehiculosDataSet : IVehiculoRepository
{
    private readonly DataSet _dataSet = new("GestionVehiculos");
    private readonly DataTable _tabla;
    private readonly string? _rutaXml;

    private readonly SemaphoreSlim _cerrojo = new(1, 1);

    private int _siguienteId = 1;
    private DateTime _fechaXmlCargado = DateTime.MinValue;

    public RepositorioVehiculosDataSet(IOptions<PersistenciaOpciones> opciones)
    {
        var ruta = opciones.Value.ArchivoXml;
        _rutaXml = string.IsNullOrWhiteSpace(ruta) ? null : Path.GetFullPath(ruta);

        _tabla = CrearTablaVehiculos();
        _dataSet.Tables.Add(_tabla);

        RecargarDesdeXmlSiHaCambiado();
    }

    private static DataTable CrearTablaVehiculos()
    {
        var tabla = new DataTable("Vehiculos");

        var id = tabla.Columns.Add("Id", typeof(int));
        tabla.Columns.Add("Marca", typeof(string)).AllowDBNull = false;
        tabla.Columns.Add("Modelo", typeof(string)).AllowDBNull = false;
        tabla.Columns.Add("Ano", typeof(int));
        tabla.Columns.Add("Precio", typeof(decimal));
        tabla.Columns.Add("Estado", typeof(string));
        tabla.Columns.Add("Descripcion", typeof(string));

        tabla.PrimaryKey = [id];
        return tabla;
    }

    private static Vehiculo AVehiculo(DataRow fila) => new()
    {
        Id = fila.Field<int>("Id"),
        Marca = fila.Field<string>("Marca") ?? string.Empty,
        Modelo = fila.Field<string>("Modelo") ?? string.Empty,
        Ano = fila.Field<int>("Ano"),
        Precio = fila.Field<decimal>("Precio"),
        Estado = Enum.TryParse<EstadoVehiculo>(fila.Field<string>("Estado"), out var estado)
            ? estado
            : EstadoVehiculo.Disponible,
        Descripcion = fila.Field<string?>("Descripcion")
    };

    private static void RellenarFila(DataRow fila, Vehiculo v)
    {
        fila["Marca"] = v.Marca;
        fila["Modelo"] = v.Modelo;
        fila["Ano"] = v.Ano;
        fila["Precio"] = v.Precio;
        fila["Estado"] = v.Estado.ToString();
        fila["Descripcion"] = (object?)v.Descripcion ?? DBNull.Value;
    }

    private IQueryable<Vehiculo> ConsultaVehiculos() =>
        _tabla.AsEnumerable()
              .Select(AVehiculo)
              .AsQueryable();

    private DataRow? BuscarFila(int id) => _tabla.Rows.Find(id);

    public Task<Vehiculo?> ObtenerPorIdAsync(int id) =>
        LeerAsync(() =>
        {
            var fila = BuscarFila(id);
            return fila is null ? null : AVehiculo(fila);
        });

    public Task<IReadOnlyList<Vehiculo>> BuscarAsync(FiltroVehiculos filtro) =>
        LeerAsync<IReadOnlyList<Vehiculo>>(() =>
            ConsultaVehiculos().AplicarFiltro(filtro).OrderBy(v => v.Id).ToList());

    public Task<PaginaResultado<Vehiculo>> BuscarPaginadoAsync(FiltroVehiculos filtro, int pagina, int tamanoPagina) =>
        LeerAsync(() =>
        {
            var consulta = ConsultaVehiculos().AplicarFiltro(filtro);
            return new PaginaResultado<Vehiculo>
            {
                Total = consulta.Count(),
                Elementos = consulta.Paginar(pagina, tamanoPagina).ToList(),
                Pagina = pagina,
                TamanoPagina = tamanoPagina
            };
        });

    public Task<IReadOnlyList<string>> ObtenerMarcasAsync() =>
        LeerAsync<IReadOnlyList<string>>(() =>
            _tabla.AsEnumerable()
                  .Select(f => f.Field<string>("Marca") ?? string.Empty)
                  .Distinct(StringComparer.OrdinalIgnoreCase)
                  .OrderBy(m => m)
                  .ToList());

    public Task<int> ContarAsync() =>
        LeerAsync(() => _tabla.AsEnumerable().Count());

    public Task<Vehiculo> CrearAsync(Vehiculo vehiculo) =>
        EscribirAsync(() =>
        {
            vehiculo.Id = _siguienteId++;
            var fila = _tabla.NewRow();
            fila["Id"] = vehiculo.Id;
            RellenarFila(fila, vehiculo);
            _tabla.Rows.Add(fila);
            return vehiculo;
        });

    public Task<bool> ActualizarAsync(Vehiculo vehiculo) =>
        EscribirAsync(() =>
        {
            var fila = BuscarFila(vehiculo.Id);
            if (fila is null)
                return false;

            RellenarFila(fila, vehiculo);
            return true;
        });

    public Task<bool> EliminarAsync(int id) =>
        EscribirAsync(() =>
        {
            var fila = BuscarFila(id);
            if (fila is null)
                return false;

            fila.Delete();
            return true;
        });

    public Task<int> ImportarAsync(IEnumerable<Vehiculo> vehiculos) =>
        EscribirAsync(() =>
        {
            var insertados = 0;
            _tabla.BeginLoadData();
            foreach (var v in vehiculos)
            {
                var fila = _tabla.NewRow();
                fila["Id"] = _siguienteId++;
                RellenarFila(fila, v);
                _tabla.Rows.Add(fila);
                insertados++;
            }
            _tabla.EndLoadData();
            return insertados;
        });

    private async Task<T> LeerAsync<T>(Func<T> lectura)
    {
        await _cerrojo.WaitAsync();
        try
        {
            RecargarDesdeXmlSiHaCambiado();
            return lectura();
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    private async Task<T> EscribirAsync<T>(Func<T> escritura)
    {
        await _cerrojo.WaitAsync();
        try
        {
            RecargarDesdeXmlSiHaCambiado();
            var resultado = escritura();
            await GuardarXmlAsync();
            _tabla.AcceptChanges();
            return resultado;
        }
        catch
        {
            _tabla.RejectChanges();
            throw;
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    private async Task GuardarXmlAsync()
    {
        if (_rutaXml is null)
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(_rutaXml)!);

        var temporal = _rutaXml + ".tmp";
        await Task.Run(() => _dataSet.WriteXml(temporal, XmlWriteMode.IgnoreSchema));
        File.Move(temporal, _rutaXml, overwrite: true);
        _fechaXmlCargado = File.GetLastWriteTimeUtc(_rutaXml);
    }

    private void RecargarDesdeXmlSiHaCambiado()
    {
        if (_rutaXml is null || !File.Exists(_rutaXml))
            return;

        var fechaArchivo = File.GetLastWriteTimeUtc(_rutaXml);
        if (fechaArchivo <= _fechaXmlCargado)
            return;

        try
        {
            _tabla.Clear();
            _dataSet.ReadXml(_rutaXml, XmlReadMode.IgnoreSchema);
            _tabla.AcceptChanges();
            _siguienteId = _tabla.AsEnumerable().Select(f => f.Field<int>("Id")).DefaultIfEmpty(0).Max() + 1;
            _fechaXmlCargado = fechaArchivo;
        }
        catch (IOException)
        {
        }
    }
}
