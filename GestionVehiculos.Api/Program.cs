using System.Text.Json.Serialization;
using GestionVehiculos.Api.Configuracion;
using GestionVehiculos.Api.Mcp;
using GestionVehiculos.Api.Mcp.Llm;
using GestionVehiculos.Api.Seguridad;
using GestionVehiculos.Persistencia;
using GestionVehiculos.Persistencia.Configuracion;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

if (args.Length > 0 && args[0] == "crear-usuario")
    return await HerramientaUsuarios.CrearUsuarioAsync(args);

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("usuarios.json", optional: true, reloadOnChange: true);

builder.Services.Configure<JwtOpciones>(builder.Configuration.GetSection(JwtOpciones.Seccion));
builder.Services.Configure<UsuariosOpciones>(builder.Configuration);
builder.Services.Configure<McpOpciones>(builder.Configuration.GetSection(McpOpciones.Seccion));
builder.Services.Configure<LlmOpciones>(builder.Configuration.GetSection(LlmOpciones.Seccion));

builder.Services.AddPersistenciaVehiculos(builder.Configuration);

builder.Services.PostConfigure<PersistenciaOpciones>(opciones =>
{
    if (!string.IsNullOrWhiteSpace(opciones.ArchivoXml) && !Path.IsPathRooted(opciones.ArchivoXml))
        opciones.ArchivoXml = Path.Combine(builder.Environment.ContentRootPath, opciones.ArchivoXml);
});

builder.Services.AddSingleton<ClaveFirmaJwt>();
builder.Services.AddSingleton<ServicioTokens>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<ClaveFirmaJwt, IOptions<JwtOpciones>>((opciones, clave, jwt) =>
    {
        opciones.MapInboundClaims = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Value.Emisor,
            ValidateAudience = true,
            ValidAudience = jwt.Value.Audiencia,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = clave.Clave,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddSingleton<ClienteMcpVehiculos>();
builder.Services.AddSingleton<EnrutadorReglas>();
builder.Services.AddSingleton<EnrutadorLlm>();

builder.Services.AddSingleton<ProveedorLlmLmStudio>();
builder.Services.AddScoped<ServicioConsultasMcp>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

var app = builder.Build();

await ServiciosPersistencia.InicializarMySqlAsync(app.Services, app.Logger);

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/", () => Results.Text("API de Gestión de Vehículos en marcha. Inicia sesión con POST /api/auth/login."));

await app.RunAsync();
return 0;

// Necesario para que el proyecto de pruebas pueda referenciar la API.
public partial class Program;
