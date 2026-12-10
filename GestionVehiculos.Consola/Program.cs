using System.Globalization;
using System.Text;
using GestionVehiculos.Cliente;
using GestionVehiculos.Consola;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("es-ES");

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Logging.ClearProviders();

builder.Services.AddClienteApi(builder.Configuration);
builder.Services.AddSingleton<MenuConsola>();

using var host = builder.Build();

await host.Services.GetRequiredService<MenuConsola>().EjecutarAsync();
