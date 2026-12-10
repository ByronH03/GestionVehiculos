using System.Globalization;
using System.Text;
using GestionVehiculos.Dominio.Modelos;

namespace GestionVehiculos.Consola;

public static class EntradaConsola
{
    public static string LeerTexto(string mensaje, bool obligatorio = true, string? valorPorDefecto = null)
    {
        while (true)
        {
            Console.Write(valorPorDefecto is null ? $"{mensaje}: " : $"{mensaje} [{valorPorDefecto}]: ");
            var texto = Console.ReadLine()?.Trim() ?? string.Empty;

            if (texto.Length == 0 && valorPorDefecto is not null)
                return valorPorDefecto;
            if (texto.Length > 0 || !obligatorio)
                return texto;

            Escribir("  Este campo es obligatorio.", ConsoleColor.Yellow);
        }
    }

    public static int? LeerEntero(string mensaje, int minimo = int.MinValue, int maximo = int.MaxValue,
        bool obligatorio = true, int? valorPorDefecto = null)
    {
        while (true)
        {
            var texto = LeerTexto(mensaje, obligatorio && valorPorDefecto is null, valorPorDefecto?.ToString());
            if (texto.Length == 0)
                return null;

            if (int.TryParse(texto, out var numero) && numero >= minimo && numero <= maximo)
                return numero;

            Escribir($"  Escribe un número entero entre {minimo} y {maximo}.", ConsoleColor.Yellow);
        }
    }

    public static decimal? LeerDecimal(string mensaje, bool obligatorio = true, decimal? valorPorDefecto = null)
    {
        while (true)
        {
            var texto = LeerTexto(mensaje, obligatorio && valorPorDefecto is null,
                valorPorDefecto?.ToString(CultureInfo.CurrentCulture));
            if (texto.Length == 0)
                return null;

            // Se acepta tanto "18990,50" (formato español) como "18990.50".
            if (decimal.TryParse(texto, NumberStyles.Number, CultureInfo.CurrentCulture, out var numero) ||
                decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out numero))
                return numero;

            Escribir("  Escribe un número válido.", ConsoleColor.Yellow);
        }
    }

    public static EstadoVehiculo? LeerEstado(string mensaje, bool obligatorio = true, EstadoVehiculo? valorPorDefecto = null)
    {
        var estados = Enum.GetValues<EstadoVehiculo>();
        Console.WriteLine($"{mensaje}: " + string.Join("  ", estados.Select((e, i) => $"{i + 1}={e}")));

        var opcion = LeerEntero("  Opción", 1, estados.Length, obligatorio,
            valorPorDefecto is null ? null : Array.IndexOf(estados, valorPorDefecto.Value) + 1);

        return opcion is null ? null : estados[opcion.Value - 1];
    }

    public static string LeerClave(string mensaje)
    {
        Console.Write($"{mensaje}: ");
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

    public static bool Confirmar(string mensaje) =>
        LeerTexto($"{mensaje} (s/n)", obligatorio: true).StartsWith("s", StringComparison.OrdinalIgnoreCase);

    public static void Escribir(string texto, ConsoleColor color)
    {
        var anterior = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(texto);
        Console.ForegroundColor = anterior;
    }

    public static void Pausa()
    {
        Console.Write("\nPulsa Intro para continuar...");
        Console.ReadLine();
    }
}
