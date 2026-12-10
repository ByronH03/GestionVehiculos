using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GestionVehiculos.Api.Mcp;

public sealed partial class EnrutadorReglas : IEnrutadorConsultas
{
    public string Nombre => "Reglas";

    public Task<DecisionEnrutador?> DecidirAsync(string pregunta, ContextoEnrutado contexto, CancellationToken cancelacion) =>
        Task.FromResult(Decidir(pregunta, contexto.MarcasConocidas));

    public static DecisionEnrutador? Decidir(string pregunta, IReadOnlyCollection<string> marcasConocidas)
    {
        var texto = Normalizar(pregunta);
        var argumentos = new Dictionary<string, object?>();

        // 1) Un vehículo concreto por su Id: "vehículo con id 42", "id 7"
        var porId = RegexId().Match(texto);
        if (porId.Success)
            return new DecisionEnrutador("obtener_vehiculo",
                new Dictionary<string, object?> { ["id"] = int.Parse(porId.Groups[1].Value) });

        // 2) Lista de marcas: "¿qué marcas hay?"
        if (RegexMarcas().IsMatch(texto))
            return new DecisionEnrutador("listar_marcas", []);

        // 3) Filtros
        var marca = marcasConocidas
            .OrderByDescending(m => m.Length)
            .FirstOrDefault(m => m.Length > 1 &&
                                 Regex.IsMatch(texto, $@"\b{Regex.Escape(Normalizar(m))}\b"));
        if (marca is not null)
            argumentos["marca"] = marca;

        var estado = DetectarEstado(texto);
        if (estado is not null)
            argumentos["estado"] = estado;

        var tipo = TiposVehiculo.FirstOrDefault(t => Regex.IsMatch(texto, t.Patron));
        if (tipo.Termino is not null)
            argumentos["texto"] = tipo.Termino;

        texto = ExtraerAnos(texto, argumentos);
        ExtraerPrecios(texto, argumentos);

        // 4) Intención
        if (RegexEstadisticas().IsMatch(texto))
        {
            // Las estadísticas solo admiten estos filtros
            var filtrosEstadisticas = argumentos
                .Where(a => a.Key is "marca" or "estado" or "anoMinimo" or "anoMaximo" or "texto")
                .ToDictionary(a => a.Key, a => a.Value);
            return new DecisionEnrutador("estadisticas_precios", filtrosEstadisticas);
        }

        if (RegexContar().IsMatch(texto))
            return new DecisionEnrutador("contar_vehiculos", argumentos);

        if (argumentos.Count > 0 || RegexListar().IsMatch(texto))
            return new DecisionEnrutador("buscar_vehiculos", argumentos);

        return null;
    }

    private static readonly (string Patron, string Termino)[] TiposVehiculo =
    [
        (@"\belectric[oa]s?\b", "electric"),
        (@"\bhibrid[oa]s?\b", "hybrid"),
        (@"\bsuvs?\b|\btodoterrenos?\b", "SUV"),
        (@"\bdescapotables?\b|\bcabrios?\b", "Convertible"),
        (@"\bmonovolumen(es)?\b", "Minivan"),
        (@"\bpick-?ups?\b|\bcamionetas?\b", "Pickup"),
        (@"\bcupes?\b|\bcoupes?\b", "Coupe"),
        (@"\bdeportiv[oa]s?\b", "Performance"),
        (@"\bde\s+lujo\b", "Luxury")
    ];

    private static string? DetectarEstado(string texto)
    {
        if (RegexTaller().IsMatch(texto)) return "EnTaller";
        if (RegexVendido().IsMatch(texto)) return "Vendido";
        if (RegexReservado().IsMatch(texto)) return "Reservado";
        if (RegexDisponible().IsMatch(texto)) return "Disponible";
        return null;
    }

    private static string ExtraerAnos(string texto, Dictionary<string, object?> argumentos)
    {
        var desde = RegexAnoDesde().Match(texto);
        if (desde.Success)
        {
            argumentos["anoMinimo"] = int.Parse(desde.Groups["ano"].Value);
            texto = texto.Remove(desde.Index, desde.Length);
        }

        var hasta = RegexAnoHasta().Match(texto);
        if (hasta.Success)
        {
            argumentos["anoMaximo"] = int.Parse(hasta.Groups["ano"].Value);
            texto = texto.Remove(hasta.Index, hasta.Length);
        }

        var exacto = RegexAnoExacto().Match(texto);
        if (exacto.Success && !argumentos.ContainsKey("anoMinimo") && !argumentos.ContainsKey("anoMaximo"))
        {
            var ano = int.Parse(exacto.Groups["ano"].Value);
            argumentos["anoMinimo"] = ano;
            argumentos["anoMaximo"] = ano;
            texto = texto.Remove(exacto.Index, exacto.Length);
        }

        return texto;
    }

    private static void ExtraerPrecios(string texto, Dictionary<string, object?> argumentos)
    {
        var maximo = RegexPrecioMaximo().Match(texto);
        if (maximo.Success && TryLeerImporte(maximo, out var precioMaximo))
            argumentos["precioMaximo"] = precioMaximo;

        var minimo = RegexPrecioMinimo().Match(texto);
        if (minimo.Success && TryLeerImporte(minimo, out var precioMinimo))
            argumentos["precioMinimo"] = precioMinimo;
    }

    private static bool TryLeerImporte(Match coincidencia, out decimal importe)
    {
        var numero = coincidencia.Groups["num"].Value;
        var multiplicador = coincidencia.Groups["mult"].Success && coincidencia.Groups["mult"].Length > 0 ? 1000m : 1m;

        numero = Regex.IsMatch(numero, @"^\d{1,3}([.\s]\d{3})+$")
            ? numero.Replace(".", "").Replace(" ", "")
            : numero.Replace(',', '.');

        if (!decimal.TryParse(numero, NumberStyles.Number, CultureInfo.InvariantCulture, out importe))
            return false;

        importe *= multiplicador;
        return true;
    }

    public static string Normalizar(string texto)
    {
        var descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sinTildes = new StringBuilder();
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sinTildes.Append(c);
        }
        return sinTildes.ToString().Normalize(NormalizationForm.FormC);
    }

    private const string Numero = @"(?<num>\d{1,3}(?:[.\s]\d{3})+|\d+(?:[.,]\d+)?)\s*(?<mult>k\b|mil\b)?";

    [GeneratedRegex(@"\b(?:id|identificador)\s*[:#=]?\s*(\d+)\b")]
    private static partial Regex RegexId();

    [GeneratedRegex(@"\b(?:que|cuales|lista(?:r|do)?(?:\s+de)?|todas\s+las|dime\s+las|muestrame\s+las)\s+marcas\b|\bmarcas\s+(?:hay|disponibles|existen)\b")]
    private static partial Regex RegexMarcas();

    [GeneratedRegex(@"\b(?:estadisticas?|precio\s+medio|media|promedio|mas\s+caros?|mas\s+baratos?|precio\s+maximo|precio\s+minimo)\b")]
    private static partial Regex RegexEstadisticas();

    [GeneratedRegex(@"\b(?:cuantos|cuantas|numero\s+de|total\s+de|cuenta(?:me)?)\b")]
    private static partial Regex RegexContar();

    [GeneratedRegex(@"\b(?:muestra(?:me)?|lista(?:me)?|busca(?:me)?|ensena(?:me)?|ver|quiero|dame)\b.*\b(?:vehiculos?|coches?|turismos?)\b")]
    private static partial Regex RegexListar();

    [GeneratedRegex(@"\ben\s+(?:el\s+)?taller\b")]
    private static partial Regex RegexTaller();

    [GeneratedRegex(@"\bvendid[oa]s?\b")]
    private static partial Regex RegexVendido();

    [GeneratedRegex(@"\breservad[oa]s?\b")]
    private static partial Regex RegexReservado();

    [GeneratedRegex(@"\bdisponibles?\b")]
    private static partial Regex RegexDisponible();

    [GeneratedRegex(@"\b(?:desde|a\s+partir\s+de|posteriores?\s+a|despues\s+de|mas\s+nuevos?\s+que)\s+(?:el\s+|del\s+)?(?:ano\s+)?(?<ano>(?:19|20)\d{2})\b(?!\s*(?:€|euros?|\$|k\b|mil\b))")]
    private static partial Regex RegexAnoDesde();

    [GeneratedRegex(@"\b(?:antes\s+de|anteriores?\s+a|hasta|mas\s+antiguos?\s+que)\s+(?:el\s+|del\s+)?(?:ano\s+)?(?<ano>(?:19|20)\d{2})\b(?!\s*(?:€|euros?|\$|k\b|mil\b))")]
    private static partial Regex RegexAnoHasta();

    [GeneratedRegex(@"\b(?:del|de|ano|en)\s+(?:ano\s+)?(?<ano>(?:19|20)\d{2})\b(?!\s*(?:€|euros?|\$|k\b|mil\b|[.,]\d))")]
    private static partial Regex RegexAnoExacto();

    [GeneratedRegex(@"(?:menos\s+de|por\s+debajo\s+de|inferior(?:es)?\s+a|como\s+maximo|maximo(?:\s+de)?|hasta|no\s+mas\s+de|<)\s*" + Numero)]
    private static partial Regex RegexPrecioMaximo();

    [GeneratedRegex(@"(?:mas\s+de|por\s+encima\s+de|superior(?:es)?\s+a|como\s+minimo|minimo(?:\s+de)?|desde|a\s+partir\s+de|>)\s*" + Numero)]
    private static partial Regex RegexPrecioMinimo();
}
