using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Cliente;

public static class ServiciosCliente
{
    public static IServiceCollection AddClienteApi(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.Configure<ClienteApiOpciones>(configuracion.GetSection(ClienteApiOpciones.Seccion));

        servicios.AddMemoryCache();
        servicios.AddSingleton<AlmacenToken>();

        servicios.AddSingleton(proveedor =>
        {
            var opciones = proveedor.GetRequiredService<IOptions<ClienteApiOpciones>>().Value;
            var http = new HttpClient
            {
                BaseAddress = new Uri(opciones.UrlBase.EndsWith('/') ? opciones.UrlBase : opciones.UrlBase + "/"),
                Timeout = TimeSpan.FromSeconds(opciones.SegundosEspera)
            };
            return new ClienteApiVehiculos(http, proveedor.GetRequiredService<AlmacenToken>());
        });

        return servicios;
    }
}
