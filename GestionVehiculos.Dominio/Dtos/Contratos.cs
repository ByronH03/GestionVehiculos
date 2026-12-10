using GestionVehiculos.Dominio.Modelos;

namespace GestionVehiculos.Dominio.Dtos;

public record LoginPeticion(string Usuario, string Clave);

public record LoginRespuesta(string Token, DateTime ExpiraUtc, string Usuario);

public record ConfiguracionRespuesta(
    ModoPersistencia ModoActual,
    string Enrutador,
    bool MySqlDisponible,
    string? ErrorMySql,
    string ModeloLlm);

public record CambiarModoPeticion(ModoPersistencia Modo);

public record ResultadoImportacion(
    ModoPersistencia Destino,
    int FilasLeidas,
    int Importados,
    int Descartados,
    int TotalEnDestino);

public record ConsultaMcpPeticion(string Pregunta);

public record ConsultaMcpRespuesta(
    string Pregunta,
    string EnrutadorUsado,
    string? Herramienta,
    Dictionary<string, string> Argumentos,
    string Respuesta,
    List<Vehiculo> Vehiculos);

public class ResultadoHerramienta
{
    public string Texto { get; set; } = string.Empty;
    public int? Total { get; set; }
    public List<Vehiculo>? Vehiculos { get; set; }
    public List<string>? Marcas { get; set; }
}
