using GestionVehiculos.Dominio.Modelos;
using GestionVehiculos.Persistencia.Configuracion;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Persistencia;

public class EstadoPersistencia
{
    private volatile int _modoActual;

    public EstadoPersistencia(IOptions<PersistenciaOpciones> opciones)
    {
        _modoActual = (int)opciones.Value.ModoInicial;
    }

    public ModoPersistencia ModoActual => (ModoPersistencia)_modoActual;

    public bool MySqlDisponible { get; set; }

    public string? ErrorMySql { get; set; }

    public event Action<ModoPersistencia>? ModoCambiado;

    public void CambiarModo(ModoPersistencia nuevoModo)
    {
        if (nuevoModo == ModoActual)
            return;

        _modoActual = (int)nuevoModo;
        ModoCambiado?.Invoke(nuevoModo);
    }
}
