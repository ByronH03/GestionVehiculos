using GestionVehiculos.Dominio.Interfaces;
using GestionVehiculos.Dominio.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionVehiculos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VehiculosController : ControllerBase
{
    private readonly IVehiculoRepository _repositorio;

    public VehiculosController(IVehiculoRepository repositorio)
    {
        _repositorio = repositorio;
    }

    [HttpGet]
    public async Task<ActionResult<PaginaResultado<Vehiculo>>> Listar(
        [FromQuery] FiltroVehiculos filtro,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 25)
    {
        pagina = Math.Max(1, pagina);
        tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);
        return Ok(await _repositorio.BuscarPaginadoAsync(filtro, pagina, tamanoPagina));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Vehiculo>> Obtener(int id)
    {
        var vehiculo = await _repositorio.ObtenerPorIdAsync(id);
        return vehiculo is null ? NotFound() : Ok(vehiculo);
    }

    [HttpPost]
    public async Task<ActionResult<Vehiculo>> Crear([FromBody] Vehiculo vehiculo)
    {
        var creado = await _repositorio.CrearAsync(vehiculo);
        return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] Vehiculo vehiculo)
    {
        if (id != vehiculo.Id)
            return BadRequest(new ProblemDetails { Title = "El Id de la URL no coincide con el del vehículo." });

        return await _repositorio.ActualizarAsync(vehiculo) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id) =>
        await _repositorio.EliminarAsync(id) ? NoContent() : NotFound();
}
