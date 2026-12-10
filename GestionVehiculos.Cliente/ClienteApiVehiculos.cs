using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GestionVehiculos.Dominio.Dtos;
using GestionVehiculos.Dominio.Modelos;

namespace GestionVehiculos.Cliente;

public class ClienteApiVehiculos
{
    public static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;
    private readonly AlmacenToken _tokens;

    public ClienteApiVehiculos(HttpClient http, AlmacenToken tokens)
    {
        _http = http;
        _tokens = tokens;
    }

    public Uri? UrlBase => _http.BaseAddress;

    public LoginRespuesta? Sesion => _tokens.Sesion;

    public async Task<LoginRespuesta> LoginAsync(string usuario, string clave, CancellationToken cancelacion = default)
    {
        using var respuesta = await _http.PostAsJsonAsync("api/auth/login", new LoginPeticion(usuario, clave),
            OpcionesJson, cancelacion);

        var sesion = await LeerAsync<LoginRespuesta>(respuesta, cancelacion);
        _tokens.Guardar(sesion);
        return sesion;
    }

    public void CerrarSesion() => _tokens.Borrar();

    public Task<PaginaResultado<Vehiculo>> ListarAsync(FiltroVehiculos filtro, int pagina, int tamanoPagina,
        CancellationToken cancelacion = default)
    {
        var url = "api/vehiculos" + CrearQuery(filtro, pagina, tamanoPagina);
        return EnviarAsync<PaginaResultado<Vehiculo>>(HttpMethod.Get, url, null, cancelacion);
    }

    public async Task<Vehiculo?> ObtenerAsync(int id, CancellationToken cancelacion = default)
    {
        try
        {
            return await EnviarAsync<Vehiculo>(HttpMethod.Get, $"api/vehiculos/{id}", null, cancelacion);
        }
        catch (ExcepcionApi ex) when (ex.Codigo == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task<Vehiculo> CrearAsync(Vehiculo vehiculo, CancellationToken cancelacion = default) =>
        EnviarAsync<Vehiculo>(HttpMethod.Post, "api/vehiculos", JsonContent.Create(vehiculo, options: OpcionesJson), cancelacion);

    public Task ActualizarAsync(Vehiculo vehiculo, CancellationToken cancelacion = default) =>
        EnviarSinRespuestaAsync(HttpMethod.Put, $"api/vehiculos/{vehiculo.Id}",
            JsonContent.Create(vehiculo, options: OpcionesJson), cancelacion);

    public Task EliminarAsync(int id, CancellationToken cancelacion = default) =>
        EnviarSinRespuestaAsync(HttpMethod.Delete, $"api/vehiculos/{id}", null, cancelacion);

    public Task<ConfiguracionRespuesta> ObtenerConfiguracionAsync(CancellationToken cancelacion = default) =>
        EnviarAsync<ConfiguracionRespuesta>(HttpMethod.Get, "api/configuracion", null, cancelacion);

    public Task<ConfiguracionRespuesta> CambiarModoAsync(ModoPersistencia modo, CancellationToken cancelacion = default) =>
        EnviarAsync<ConfiguracionRespuesta>(HttpMethod.Put, "api/configuracion/modo",
            JsonContent.Create(new CambiarModoPeticion(modo), options: OpcionesJson), cancelacion);

    public async Task<ResultadoImportacion> ImportarCsvAsync(string rutaCsv, ModoPersistencia destino,
        CancellationToken cancelacion = default)
    {
        await using var archivo = File.OpenRead(rutaCsv);

        using var formulario = new MultipartFormDataContent();
        var contenido = new StreamContent(archivo);
        contenido.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        formulario.Add(contenido, "archivo", Path.GetFileName(rutaCsv));

        return await EnviarAsync<ResultadoImportacion>(HttpMethod.Post, $"api/importacion/csv?destino={destino}",
            formulario, cancelacion);
    }

    public Task<ResultadoImportacion> MigrarMemoriaAMySqlAsync(CancellationToken cancelacion = default) =>
        EnviarAsync<ResultadoImportacion>(HttpMethod.Post, "api/importacion/migrar", null, cancelacion);

    public Task<ConsultaMcpRespuesta> ConsultarMcpAsync(string pregunta, CancellationToken cancelacion = default) =>
        EnviarAsync<ConsultaMcpRespuesta>(HttpMethod.Post, "api/mcp/consulta",
            JsonContent.Create(new ConsultaMcpPeticion(pregunta), options: OpcionesJson), cancelacion);

    private HttpRequestMessage CrearPeticion(HttpMethod metodo, string url, HttpContent? contenido)
    {
        var token = _tokens.Sesion?.Token
                    ?? throw new ExcepcionApi("No has iniciado sesión o tu sesión ha caducado. Vuelve a iniciar sesión.",
                        HttpStatusCode.Unauthorized);

        var peticion = new HttpRequestMessage(metodo, url) { Content = contenido };
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return peticion;
    }

    private async Task<T> EnviarAsync<T>(HttpMethod metodo, string url, HttpContent? contenido, CancellationToken cancelacion)
    {
        using var peticion = CrearPeticion(metodo, url, contenido);
        using var respuesta = await EnviarConControlAsync(peticion, cancelacion);
        return await LeerAsync<T>(respuesta, cancelacion);
    }

    private async Task EnviarSinRespuestaAsync(HttpMethod metodo, string url, HttpContent? contenido, CancellationToken cancelacion)
    {
        using var peticion = CrearPeticion(metodo, url, contenido);
        using var respuesta = await EnviarConControlAsync(peticion, cancelacion);
        if (!respuesta.IsSuccessStatusCode)
            throw await CrearErrorAsync(respuesta);
    }

    private async Task<HttpResponseMessage> EnviarConControlAsync(HttpRequestMessage peticion, CancellationToken cancelacion)
    {
        try
        {
            return await _http.SendAsync(peticion, cancelacion);
        }
        catch (HttpRequestException ex)
        {
            throw new ExcepcionApi($"No se puede conectar con la API en {_http.BaseAddress}. ¿Está arrancada? ({ex.Message})",
                HttpStatusCode.ServiceUnavailable);
        }
    }

    private async Task<T> LeerAsync<T>(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (!respuesta.IsSuccessStatusCode)
            throw await CrearErrorAsync(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<T>(OpcionesJson, cancelacion)
               ?? throw new ExcepcionApi("La API devolvió una respuesta vacía.", respuesta.StatusCode);
    }

    private async Task<ExcepcionApi> CrearErrorAsync(HttpResponseMessage respuesta)
    {
        if (respuesta.StatusCode == HttpStatusCode.Unauthorized && _tokens.Sesion is not null && respuesta.RequestMessage?.RequestUri?.AbsolutePath.EndsWith("/login") != true)
        {
            _tokens.Borrar();
            return new ExcepcionApi("Tu sesión ha caducado. Vuelve a iniciar sesión.", respuesta.StatusCode);
        }

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        var mensaje = $"Error {(int)respuesta.StatusCode} ({respuesta.ReasonPhrase})";

        try
        {
            using var json = JsonDocument.Parse(cuerpo);
            var raiz = json.RootElement;
            var partes = new List<string>();

            if (raiz.TryGetProperty("title", out var titulo)) partes.Add(titulo.GetString() ?? "");
            if (raiz.TryGetProperty("detail", out var detalle)) partes.Add(detalle.GetString() ?? "");
            if (raiz.TryGetProperty("errors", out var errores) && errores.ValueKind == JsonValueKind.Object)
            {
                foreach (var campo in errores.EnumerateObject())
                    partes.Add($"{campo.Name}: {string.Join(" ", campo.Value.EnumerateArray().Select(e => e.GetString()))}");
            }

            if (partes.Count > 0)
                mensaje = string.Join(" ", partes.Where(p => p.Length > 0));
        }
        catch (JsonException)
        {
            // El cuerpo no era JSON: se queda el mensaje genérico.
        }

        return new ExcepcionApi(mensaje, respuesta.StatusCode);
    }

    private static string CrearQuery(FiltroVehiculos f, int pagina, int tamanoPagina)
    {
        var partes = new List<string> { $"pagina={pagina}", $"tamanoPagina={tamanoPagina}" };

        void Anadir(string nombre, object? valor)
        {
            var texto = Convert.ToString(valor, CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(texto))
                partes.Add($"{nombre}={Uri.EscapeDataString(texto)}");
        }

        Anadir("texto", f.Texto);
        Anadir("marca", f.Marca);
        Anadir("precioMinimo", f.PrecioMinimo);
        Anadir("precioMaximo", f.PrecioMaximo);
        Anadir("anoMinimo", f.AnoMinimo);
        Anadir("anoMaximo", f.AnoMaximo);
        Anadir("estado", f.Estado);

        return "?" + string.Join("&", partes);
    }
}
