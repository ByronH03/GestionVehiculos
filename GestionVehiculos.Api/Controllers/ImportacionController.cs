using GestionVehiculos.Dominio.Dtos;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia;
using GestionVehiculos.Persistencia.Importacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionVehiculos.Api.Controllers;

[ApiController]
[Route("api/importacion")]
[Authorize]
public class ImportacionController : ControllerBase
{
    private readonly ProveedorRepositorios _repositorios;
    private readonly EstadoPersistencia _estado;

    public ImportacionController(ProveedorRepositorios repositorios, EstadoPersistencia estado)
    {
        _repositorios = repositorios;
        _estado = estado;
    }

    [HttpPost("csv")]
    [RequestSizeLimit(200_000_000)]
    public async Task<ActionResult<ResultadoImportacion>> ImportarCsv(
        IFormFile archivo,
        [FromQuery] ModoPersistencia destino,
        CancellationToken cancelacion)
    {
        if (destino == ModoPersistencia.MySql && !_estado.MySqlDisponible)
            return Conflict(new ProblemDetails { Title = "MySQL no está disponible.", Detail = _estado.ErrorMySql });

        ResultadoLecturaCsv lectura;
        try
        {
            await using var flujo = archivo.OpenReadStream();
            lectura = await ImportadorCsvVehiculos.LeerAsync(flujo, cancelacion);
        }
        catch (FormatException ex)
        {
            return BadRequest(new ProblemDetails { Title = "El CSV no tiene el formato esperado.", Detail = ex.Message });
        }

        var repositorio = _repositorios.Obtener(destino);
        var importados = await repositorio.ImportarAsync(lectura.Vehiculos);

        return Ok(new ResultadoImportacion(destino, lectura.FilasLeidas, importados, lectura.FilasDescartadas,
            await repositorio.ContarAsync()));
    }

    [HttpPost("migrar")]
    public async Task<ActionResult<ResultadoImportacion>> MigrarMemoriaAMySql()
    {
        if (!_estado.MySqlDisponible)
            return Conflict(new ProblemDetails { Title = "MySQL no está disponible.", Detail = _estado.ErrorMySql });

        var memoria = _repositorios.Obtener(ModoPersistencia.Memoria);
        var mysql = _repositorios.Obtener(ModoPersistencia.MySql);

        if (await mysql.ContarAsync() > 0)
            return Conflict(new ProblemDetails { Title = "MySQL ya tiene vehículos: no se migra para no duplicarlos." });

        var vehiculos = await memoria.BuscarAsync(new FiltroVehiculos());
        var importados = await mysql.ImportarAsync(vehiculos);

        return Ok(new ResultadoImportacion(ModoPersistencia.MySql, vehiculos.Count, importados, 0,
            await mysql.ContarAsync()));
    }
}
