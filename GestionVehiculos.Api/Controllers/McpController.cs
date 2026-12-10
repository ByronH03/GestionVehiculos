using GestionVehiculos.Api.Mcp;
using GestionVehiculos.Dominio.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionVehiculos.Api.Controllers;

[ApiController]
[Route("api/mcp")]
[Authorize]
public class McpController : ControllerBase
{
    private readonly ServicioConsultasMcp _consultas;

    public McpController(ServicioConsultasMcp consultas)
    {
        _consultas = consultas;
    }

    [HttpPost("consulta")]
    public async Task<ActionResult<ConsultaMcpRespuesta>> Consultar([FromBody] ConsultaMcpPeticion peticion,
        CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(peticion.Pregunta))
            return BadRequest(new ProblemDetails { Title = "La pregunta no puede estar vacía." });

        return Ok(await _consultas.ConsultarAsync(peticion.Pregunta, cancelacion));
    }

    [HttpGet("herramientas")]
    public async Task<ActionResult<IReadOnlyList<HerramientaMcp>>> Herramientas(CancellationToken cancelacion) =>
        Ok(await _consultas.ListarHerramientasAsync(cancelacion));
}
