using GestionVehiculos.Dominio.Modelos;
using MySqlConnector;

namespace GestionVehiculos.Persistencia.Configuracion;

public class PersistenciaOpciones
{
    public const string Seccion = "Persistencia";

    public ModoPersistencia ModoInicial { get; set; } = ModoPersistencia.Memoria;

    public string CadenaConexionMySql { get; set; } = string.Empty;

    public string? ClaveMySql { get; set; }

    public string VersionMySql { get; set; } = "8.0.36";

    public string? ArchivoXml { get; set; }

    public string ObtenerCadenaConexionCompleta()
    {
        var constructor = new MySqlConnectionStringBuilder(CadenaConexionMySql);
        if (!string.IsNullOrEmpty(ClaveMySql))
            constructor.Password = ClaveMySql;
        return constructor.ConnectionString;
    }
}
