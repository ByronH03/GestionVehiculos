using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GestionVehiculos.Api.Mcp.Llm;

namespace GestionVehiculos.Api.Mcp;

public sealed partial class EnrutadorLlm : IEnrutadorConsultas
{
    private readonly ProveedorLlmLmStudio _proveedor;

    public EnrutadorLlm(ProveedorLlmLmStudio proveedor)
    {
        _proveedor = proveedor;
    }

    public string Nombre => "LLM";

    public string Descripcion => _proveedor.Descripcion;

    public async Task<DecisionEnrutador?> DecidirAsync(string pregunta, ContextoEnrutado contexto, CancellationToken cancelacion)
    {
        var texto = await _proveedor.CompletarAsync(ConstruirInstrucciones(contexto), pregunta, cancelacion);
        return Interpretar(texto);
    }

    private static string ConstruirInstrucciones(ContextoEnrutado contexto)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Eres el enrutador de consultas de una aplicación de gestión de vehículos.");
        sb.AppendLine("Tu tarea es elegir UNA herramienta MCP y sus argumentos para responder a la pregunta del usuario.");
        sb.AppendLine();
        sb.AppendLine("Herramientas disponibles (nombre, descripción y esquema JSON de argumentos):");
        foreach (var h in contexto.Herramientas)
            sb.AppendLine($"- {h.Nombre}: {h.Descripcion}\n  Esquema: {h.EsquemaJson}");
        sb.AppendLine();
        sb.AppendLine("Marcas que existen en los datos: " + string.Join(", ", contexto.MarcasConocidas.Take(300)));
        sb.AppendLine("Estados válidos: Disponible, Reservado, Vendido, EnTaller. Los precios están en euros.");
        sb.AppendLine("Los datos vienen de un dataset de Kaggle en INGLÉS: la descripción incluye términos como " +
                      "\"electric\", \"Hybrid\", \"4dr SUV\", \"Minivan\", \"Convertible\", \"Coupe\", \"Sedan\", \"Pickup\", " +
                      "\"Luxury\", \"Performance\". El argumento \"texto\" debe ser UNA sola palabra en inglés de ese tipo.");
        sb.AppendLine("Traduce los conceptos: familiar → texto \"SUV\" o \"Minivan\"; barato → precioMaximo 20000; " +
                      "caro o de lujo → texto \"Luxury\"; deportivo → texto \"Performance\"; eléctrico → texto \"electric\".");
        sb.AppendLine();
        sb.AppendLine("Responde SOLO con un objeto JSON, sin texto antes ni después y sin bloques de código, con esta forma:");
        sb.AppendLine("{\"herramienta\": \"<nombre>\", \"argumentos\": { ... }}");
        sb.AppendLine("Usa solo argumentos que aparezcan en el esquema de la herramienta y escribe la marca tal como aparece en la lista.");
        sb.AppendLine("Ejemplo: «Toyota baratos» → {\"herramienta\": \"buscar_vehiculos\", \"argumentos\": {\"marca\": \"Toyota\", \"precioMaximo\": 20000}}");
        sb.AppendLine("Si la pregunta no trata sobre los vehículos, responde: {\"herramienta\": null, \"respuesta\": \"<respuesta breve en español>\"}");
        return sb.ToString();
    }

    public static DecisionEnrutador? Interpretar(string texto)
    {
        texto = RegexPensamiento().Replace(texto, string.Empty);

        var inicio = texto.IndexOf('{');
        var fin = texto.LastIndexOf('}');
        if (inicio < 0 || fin <= inicio)
            return null;

        JsonDocument documento;
        try
        {
            documento = JsonDocument.Parse(texto[inicio..(fin + 1)]);
        }
        catch (JsonException)
        {
            return null;
        }

        using (documento)
        {
            var raiz = documento.RootElement;

            string? herramienta = raiz.TryGetProperty("herramienta", out var h) && h.ValueKind == JsonValueKind.String
                ? h.GetString()
                : null;

            var argumentos = new Dictionary<string, object?>();
            if (raiz.TryGetProperty("argumentos", out var args) && args.ValueKind == JsonValueKind.Object)
            {
                foreach (var propiedad in args.EnumerateObject())
                {
                    argumentos[propiedad.Name] = propiedad.Value.ValueKind switch
                    {
                        JsonValueKind.String => propiedad.Value.GetString(),
                        JsonValueKind.Number => propiedad.Value.GetDecimal(),
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => null
                    };
                }
            }

            string? respuestaDirecta = raiz.TryGetProperty("respuesta", out var r) && r.ValueKind == JsonValueKind.String
                ? r.GetString()
                : null;

            return new DecisionEnrutador(herramienta, argumentos, respuestaDirecta);
        }
    }

    [GeneratedRegex(@"<think>.*?</think>", RegexOptions.Singleline)]
    private static partial Regex RegexPensamiento();
}
