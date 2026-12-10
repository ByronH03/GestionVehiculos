namespace GestionVehiculos.Api.Mcp;

public record DecisionEnrutador(string? Herramienta, Dictionary<string, object?> Argumentos, string? Respuesta = null);

public record ContextoEnrutado(IReadOnlyList<HerramientaMcp> Herramientas, IReadOnlyList<string> MarcasConocidas);

public interface IEnrutadorConsultas
{
    string Nombre { get; }

    Task<DecisionEnrutador?> DecidirAsync(string pregunta, ContextoEnrutado contexto, CancellationToken cancelacion);
}
