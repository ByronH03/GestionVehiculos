namespace GestionVehiculos.Cliente;

public class ClienteApiOpciones
{
    public const string Seccion = "Api";

    public string UrlBase { get; set; } = "http://localhost:5191/";

    public int SegundosEspera { get; set; } = 300;
}
