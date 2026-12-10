using GestionVehiculos.Api.Configuracion;
using GestionVehiculos.Persistencia;
using GestionVehiculos.Persistencia.Configuracion;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace GestionVehiculos.Api.Mcp;

public record HerramientaMcp(string Nombre, string Descripcion, string EsquemaJson);

public sealed class ClienteMcpVehiculos : IAsyncDisposable
{
    private readonly McpOpciones _opcionesMcp;
    private readonly IOptions<PersistenciaOpciones> _opcionesPersistencia;
    private readonly EstadoPersistencia _estado;
    private readonly ILoggerFactory _fabricaLogs;
    private readonly ILogger<ClienteMcpVehiculos> _logger;
    private readonly SemaphoreSlim _cerrojo = new(1, 1);

    private McpClient? _cliente;

    public ClienteMcpVehiculos(
        IOptions<McpOpciones> opcionesMcp,
        IOptions<PersistenciaOpciones> opcionesPersistencia,
        EstadoPersistencia estado,
        ILoggerFactory fabricaLogs)
    {
        _opcionesMcp = opcionesMcp.Value;
        _opcionesPersistencia = opcionesPersistencia;
        _estado = estado;
        _fabricaLogs = fabricaLogs;
        _logger = fabricaLogs.CreateLogger<ClienteMcpVehiculos>();

        _estado.ModoCambiado += nuevoModo => _ = ReiniciarAsync();
    }

    public async Task<IReadOnlyList<HerramientaMcp>> ListarHerramientasAsync(CancellationToken cancelacion)
    {
        var cliente = await ObtenerClienteAsync(cancelacion);
        var herramientas = await cliente.ListToolsAsync(cancellationToken: cancelacion);

        return herramientas
            .Select(h => new HerramientaMcp(h.Name, h.Description, h.JsonSchema.GetRawText()))
            .ToList();
    }

    public async Task<string> LlamarHerramientaAsync(string nombre, IReadOnlyDictionary<string, object?> argumentos,
        CancellationToken cancelacion)
    {
        var cliente = await ObtenerClienteAsync(cancelacion);

        try
        {
            var resultado = await cliente.CallToolAsync(nombre, argumentos, cancellationToken: cancelacion);

            var texto = string.Join("\n", resultado.Content.OfType<TextContentBlock>().Select(b => b.Text));

            if (resultado.IsError == true)
                throw new InvalidOperationException($"La herramienta '{nombre}' devolvió un error: {texto}");

            return texto;
        }
        catch (Exception ex) when (ex is not InvalidOperationException and not OperationCanceledException)
        {
            await ReiniciarAsync();
            throw;
        }
    }

    private async Task<McpClient> ObtenerClienteAsync(CancellationToken cancelacion)
    {
        if (_cliente is not null)
            return _cliente;

        await _cerrojo.WaitAsync(cancelacion);
        try
        {
            if (_cliente is null)
            {
                var rutaServidor = string.IsNullOrWhiteSpace(_opcionesMcp.RutaServidor)
                    ? Path.Combine(AppContext.BaseDirectory, "GestionVehiculos.Mcp.dll")
                    : Path.GetFullPath(_opcionesMcp.RutaServidor);

                if (!File.Exists(rutaServidor))
                    throw new FileNotFoundException("No se encuentra el servidor MCP. Compila la solución completa.", rutaServidor);

                // Transporte STDIO: "dotnet GestionVehiculos.Mcp.dll" como proceso hijo.
                var transporte = new StdioClientTransport(new StdioClientTransportOptions
                {
                    Name = "servidor-vehiculos",
                    Command = "dotnet",
                    Arguments = [rutaServidor],
                    WorkingDirectory = Path.GetDirectoryName(rutaServidor),
                    EnvironmentVariables = CrearVariablesEntorno()
                });

                _logger.LogInformation("Arrancando servidor MCP ({Modo}): {Ruta}", _estado.ModoActual, rutaServidor);
                _cliente = await McpClient.CreateAsync(transporte, loggerFactory: _fabricaLogs, cancellationToken: cancelacion);
            }

            return _cliente;
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    private Dictionary<string, string?> CrearVariablesEntorno()
    {
        var p = _opcionesPersistencia.Value;
        return new Dictionary<string, string?>
        {
            ["Persistencia__ModoInicial"] = _estado.ModoActual.ToString(),
            ["Persistencia__CadenaConexionMySql"] = p.CadenaConexionMySql,
            ["Persistencia__ClaveMySql"] = p.ClaveMySql ?? string.Empty,
            ["Persistencia__VersionMySql"] = p.VersionMySql,
            ["Persistencia__ArchivoXml"] = p.ArchivoXml ?? string.Empty
        };
    }

    public async Task ReiniciarAsync()
    {
        await _cerrojo.WaitAsync();
        try
        {
            if (_cliente is not null)
            {
                await _cliente.DisposeAsync();
                _cliente = null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al cerrar el servidor MCP.");
            _cliente = null;
        }
        finally
        {
            _cerrojo.Release();
        }
    }

    public async ValueTask DisposeAsync() => await ReiniciarAsync();
}
