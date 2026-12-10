using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using GestionVehiculos.Api.Configuracion;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Api.Mcp.Llm;

public sealed class ProveedorLlmLmStudio
{
    private readonly LlmOpciones _opciones;
    private readonly HttpClient _http;
    private readonly ILogger<ProveedorLlmLmStudio> _logger;
    private string? _modeloDetectado;

    public ProveedorLlmLmStudio(IOptions<LlmOpciones> opciones, ILogger<ProveedorLlmLmStudio> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
        _http = new HttpClient
        {
            BaseAddress = new Uri(_opciones.UrlLmStudio.EndsWith('/') ? _opciones.UrlLmStudio : _opciones.UrlLmStudio + "/"),
            Timeout = TimeSpan.FromSeconds(_opciones.SegundosEspera)
        };
    }

    public string Descripcion =>
        $"LM Studio · {(string.IsNullOrWhiteSpace(_opciones.Modelo) ? _modeloDetectado ?? "primer modelo disponible" : _opciones.Modelo)} ({_http.BaseAddress})";

    public async Task<string> CompletarAsync(string instrucciones, string pregunta, CancellationToken cancelacion)
    {
        try
        {
            var modelo = await ObtenerModeloAsync(cancelacion);

            var peticion = new
            {
                model = modelo,
                messages = new object[]
                {
                    new { role = "system", content = instrucciones },
                    new { role = "user", content = pregunta }
                },
                temperature = 0,
                max_tokens = _opciones.MaxTokens,
                stream = false
            };

            using var respuesta = await _http.PostAsJsonAsync("chat/completions", peticion, cancelacion);
            var cuerpo = await respuesta.Content.ReadAsStringAsync(cancelacion);

            if (!respuesta.IsSuccessStatusCode)
                throw new InvalidOperationException($"LM Studio respondió {(int)respuesta.StatusCode}: {cuerpo}");

            var texto = JsonNode.Parse(cuerpo)?["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? string.Empty;
            _logger.LogInformation("Respuesta de LM Studio ({Modelo}): {Texto}", modelo, texto);
            return texto;
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"No se puede conectar con LM Studio en {_http.BaseAddress}. Abre LM Studio y arranca el servidor " +
                $"(pestaña Developer → Start Server, o el comando «lms server start»). Detalle: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
        {
            throw new InvalidOperationException(
                $"LM Studio no ha respondido en {_opciones.SegundosEspera} s. La primera consulta tarda más porque carga el modelo; vuelve a intentarlo.");
        }
    }

    private async Task<string> ObtenerModeloAsync(CancellationToken cancelacion)
    {
        if (!string.IsNullOrWhiteSpace(_opciones.Modelo))
            return _opciones.Modelo;

        if (_modeloDetectado is not null)
            return _modeloDetectado;

        using var documento = JsonDocument.Parse(await _http.GetStringAsync("models", cancelacion));
        _modeloDetectado = documento.RootElement.GetProperty("data").EnumerateArray()
            .Select(m => m.GetProperty("id").GetString())
            .FirstOrDefault(id => id is not null && !id.Contains("embed", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("LM Studio no tiene ningún modelo de chat descargado.");

        return _modeloDetectado;
    }
}
