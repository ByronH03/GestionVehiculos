using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using GestionVehiculos.Api.Configuracion;
using GestionVehiculos.Dominio.Dtos;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Api.Mcp;

public class ServicioConsultasMcp
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ClienteMcpVehiculos _mcp;
    private readonly EnrutadorReglas _reglas;
    private readonly EnrutadorLlm _llm;
    private readonly McpOpciones _opciones;

    public ServicioConsultasMcp(ClienteMcpVehiculos mcp, EnrutadorReglas reglas, EnrutadorLlm llm, IOptions<McpOpciones> opciones)
    {
        _mcp = mcp;
        _reglas = reglas;
        _llm = llm;
        _opciones = opciones.Value;
    }

    public Task<IReadOnlyList<HerramientaMcp>> ListarHerramientasAsync(CancellationToken cancelacion) =>
        _mcp.ListarHerramientasAsync(cancelacion);

    public async Task<ConsultaMcpRespuesta> ConsultarAsync(string pregunta, CancellationToken cancelacion)
    {
        var herramientas = await _mcp.ListarHerramientasAsync(cancelacion);
        var marcas = await ObtenerMarcasAsync(cancelacion);
        var contexto = new ContextoEnrutado(herramientas, marcas);

        DecisionEnrutador? decision = null;
        var enrutadorUsado = _opciones.Enrutador.ToString();

        // Primero las reglas, y si no, el LLM
        if (_opciones.Enrutador is TipoEnrutador.Reglas or TipoEnrutador.Hibrido)
        {
            decision = await _reglas.DecidirAsync(pregunta, contexto, cancelacion);
            enrutadorUsado = _reglas.Nombre;
        }

        if (decision is null && _opciones.Enrutador is TipoEnrutador.Llm or TipoEnrutador.Hibrido)
        {
            enrutadorUsado = _opciones.Enrutador == TipoEnrutador.Hibrido ? "LLM (respaldo)" : _llm.Nombre;
            try
            {
                decision = await _llm.DecidirAsync(pregunta, contexto, cancelacion);
            }
            catch (InvalidOperationException ex)
            {
                return Respuesta(pregunta, enrutadorUsado, null, [],
                    $"Las reglas no reconocen la pregunta y el LLM no está disponible. {ex.Message}");
            }
        }

        if (decision is null)
            return Respuesta(pregunta, enrutadorUsado, null, [],
                "No he entendido la consulta. Prueba, por ejemplo: «Toyota de menos de 20.000 €», " +
                "«¿cuántos vehículos vendidos hay?» o «precio medio de BMW».");

        // Respuesta directa del LLM (la pregunta no era sobre vehículos)
        if (decision.Herramienta is null)
            return Respuesta(pregunta, enrutadorUsado, null, [], decision.Respuesta ?? "Sin respuesta.");

        if (herramientas.All(h => h.Nombre != decision.Herramienta))
            return Respuesta(pregunta, enrutadorUsado, decision.Herramienta, decision.Argumentos,
                $"La herramienta «{decision.Herramienta}» no existe en el servidor MCP.");

        // Llamada a la herramienta MCP
        string json;
        try
        {
            json = await _mcp.LlamarHerramientaAsync(decision.Herramienta, decision.Argumentos, cancelacion);
        }
        catch (InvalidOperationException ex)
        {
            return Respuesta(pregunta, enrutadorUsado, decision.Herramienta, decision.Argumentos, ex.Message);
        }

        var resultado = JsonSerializer.Deserialize<ResultadoHerramienta>(json, OpcionesJson) ?? new ResultadoHerramienta();

        var texto = resultado.Marcas is { Count: > 0 }
            ? $"{resultado.Texto}\n{string.Join(", ", resultado.Marcas)}"
            : resultado.Texto;

        return new ConsultaMcpRespuesta(pregunta, enrutadorUsado, decision.Herramienta,
            ATexto(decision.Argumentos), texto, resultado.Vehiculos ?? []);
    }

    private async Task<IReadOnlyList<string>> ObtenerMarcasAsync(CancellationToken cancelacion)
    {
        var json = await _mcp.LlamarHerramientaAsync("listar_marcas", new Dictionary<string, object?>(), cancelacion);
        return JsonSerializer.Deserialize<ResultadoHerramienta>(json, OpcionesJson)?.Marcas ?? [];
    }

    private static ConsultaMcpRespuesta Respuesta(string pregunta, string enrutador, string? herramienta,
        Dictionary<string, object?> argumentos, string texto) =>
        new(pregunta, enrutador, herramienta, ATexto(argumentos), texto, []);

    private static Dictionary<string, string> ATexto(Dictionary<string, object?> argumentos) =>
        argumentos.ToDictionary(
            a => a.Key,
            a => Convert.ToString(a.Value, CultureInfo.InvariantCulture) ?? "");
}
