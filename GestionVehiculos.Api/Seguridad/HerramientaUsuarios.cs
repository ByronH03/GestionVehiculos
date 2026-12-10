using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GestionVehiculos.Api.Seguridad;

public static class HerramientaUsuarios
{
    public static async Task<int> CrearUsuarioAsync(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        var nombre = args.Length > 1 ? args[1] : LeerLinea("Nombre de usuario: ");
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return 1;
        }

        var clave = LeerClaveOculta("Contraseña (mínimo 6 caracteres): ");
        if (clave.Length < 6)
        {
            Console.WriteLine("La contraseña es demasiado corta.");
            return 1;
        }

        if (LeerClaveOculta("Repite la contraseña: ") != clave)
        {
            Console.WriteLine("Las contraseñas no coinciden.");
            return 1;
        }

        var ruta = Path.Combine(Directory.GetCurrentDirectory(), "usuarios.json");

        var raiz = File.Exists(ruta)
            ? JsonNode.Parse(await File.ReadAllTextAsync(ruta)) as JsonObject ?? new JsonObject()
            : new JsonObject();

        var usuarios = raiz["Usuarios"] as JsonArray ?? [];
        raiz["Usuarios"] = usuarios;

        var existente = usuarios.OfType<JsonObject>()
            .FirstOrDefault(u => string.Equals((string?)u["Nombre"], nombre, StringComparison.OrdinalIgnoreCase));
        if (existente is not null)
            usuarios.Remove(existente);

        usuarios.Add(new JsonObject
        {
            ["Nombre"] = nombre,
            ["HashClave"] = ServicioClaves.CrearHash(clave),
            ["Rol"] = "Admin"
        });

        await File.WriteAllTextAsync(ruta, raiz.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Usuario '{nombre}' guardado en {ruta}");
        return 0;
    }

    private static string LeerLinea(string mensaje)
    {
        Console.Write(mensaje);
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }

    private static string LeerClaveOculta(string mensaje)
    {
        Console.Write(mensaje);

        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? string.Empty;

        var clave = new StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter)
                break;

            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (clave.Length > 0)
                {
                    clave.Length--;
                    Console.Write("\b \b");
                }
            }
            else if (!char.IsControl(tecla.KeyChar))
            {
                clave.Append(tecla.KeyChar);
                Console.Write('*');
            }
        }

        Console.WriteLine();
        return clave.ToString();
    }
}
