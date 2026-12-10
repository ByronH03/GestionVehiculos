using GestionVehiculos.Dominio.Dtos;
using Microsoft.Extensions.Caching.Memory;

namespace GestionVehiculos.Cliente;

public class AlmacenToken
{
    private const string Clave = "sesion-jwt";
    private readonly IMemoryCache _cache;

    public AlmacenToken(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void Guardar(LoginRespuesta sesion)
    {
        var caducidad = new DateTimeOffset(DateTime.SpecifyKind(sesion.ExpiraUtc, DateTimeKind.Utc));
        _cache.Set(Clave, sesion, caducidad);
    }

    public LoginRespuesta? Sesion => _cache.TryGetValue(Clave, out LoginRespuesta? sesion) ? sesion : null;

    public void Borrar() => _cache.Remove(Clave);
}
