using GestionVehiculos.Api.Configuracion;
using GestionVehiculos.Api.Mcp;
using GestionVehiculos.Dominio.Dtos;
using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Api.Controllers;

[ApiController]
[Route("api/configuracion")]
[Authorize]
public class ConfiguracionController : ControllerBase
{
    private readonly EstadoPersistencia _estado;
    private readonly McpOpciones _mcp;
    private readonly EnrutadorLlm _llm;
    private readonly IServiceProvider _servicios;
    private readonly ILogger<ConfiguracionController> _logger;

    public ConfiguracionController(EstadoPersistencia estado, IOptions<McpOpciones> mcp, EnrutadorLlm llm,
        IServiceProvider servicios, ILogger<ConfiguracionController> logger)
    {
        _estado = estado;
        _mcp = mcp.Value;
        _llm = llm;
        _servicios = servicios;
        _logger = logger;
    }

    [HttpGet]
    public ActionResult<ConfiguracionRespuesta> Obtener() => Ok(CrearRespuesta());

    [HttpPut("modo")]
    public async Task<ActionResult<ConfiguracionRespuesta>> CambiarModo([FromBody] CambiarModoPeticion peticion)
    {
        if (peticion.Modo == ModoPersistencia.MySql && !_estado.MySqlDisponible)
        {
            // Quizá MySQL se ha arrancado después que la API: se vuelve a intentar.
            await ServiciosPersistencia.InicializarMySqlAsync(_servicios, _logger, HttpContext.RequestAborted);

            if (!_estado.MySqlDisponible)
                return Conflict(new ProblemDetails
                {
                    Title = "MySQL no está disponible.",
                    Detail = _estado.ErrorMySql
                });
        }

        _estado.CambiarModo(peticion.Modo);
        return Ok(CrearRespuesta());
    }

    private ConfiguracionRespuesta CrearRespuesta() => new(
        _estado.ModoActual,
        _mcp.Enrutador.ToString(),
        _estado.MySqlDisponible,
        _estado.ErrorMySql,
        _llm.Descripcion);
}
