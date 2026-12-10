namespace GestionVehiculos.Api.Configuracion;

public class JwtOpciones
{
    public const string Seccion = "Jwt";

    public string Emisor { get; set; } = "GestionVehiculos.Api";
    public string Audiencia { get; set; } = "GestionVehiculos.Clientes";
    public int MinutosExpiracion { get; set; } = 60;

    public string? Clave { get; set; }
}

public class UsuarioConfig
{
    public string Nombre { get; set; } = string.Empty;
    public string HashClave { get; set; } = string.Empty;
    public string Rol { get; set; } = "Admin";
}

public class UsuariosOpciones
{
    public List<UsuarioConfig> Usuarios { get; set; } = [];
}

public enum TipoEnrutador
{
    Reglas,
    Llm,
    Hibrido
}

public class McpOpciones
{
    public const string Seccion = "Mcp";

    public TipoEnrutador Enrutador { get; set; } = TipoEnrutador.Hibrido;

    public string? RutaServidor { get; set; }
}

public class LlmOpciones
{
    public const string Seccion = "Llm";

    public string Modelo { get; set; } = string.Empty;

    public int MaxTokens { get; set; } = 1024;

    public string UrlLmStudio { get; set; } = "http://localhost:1234/v1/";

    public int SegundosEspera { get; set; } = 180;
}
