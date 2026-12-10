using GestionVehiculos.Cliente;
using GestionVehiculos.Dominio.Dtos;
using GestionVehiculos.Dominio.Modelos;
using static GestionVehiculos.Consola.EntradaConsola;

namespace GestionVehiculos.Consola;

public class MenuConsola
{
    private const int TamanoPagina = 15;
    private readonly ClienteApiVehiculos _api;

    public MenuConsola(ClienteApiVehiculos api)
    {
        _api = api;
    }

    public async Task EjecutarAsync()
    {
        while (true)
        {
            MostrarMenu();
            var opcion = LeerEntero("Opción", 0, 11);
            if (opcion == 0)
                break;

            try
            {
                // Todas las opciones salvo el login necesitan una sesión.
                if (opcion != 1 && _api.Sesion is null)
                {
                    Escribir("Primero tienes que iniciar sesión (opción 1).", ConsoleColor.Yellow);
                    await IniciarSesionAsync();
                    if (_api.Sesion is null)
                        continue;
                }

                switch (opcion)
                {
                    case 1: await IniciarSesionAsync(); break;
                    case 2: await ListarAsync(new FiltroVehiculos()); break;
                    case 3: await BuscarAsync(); break;
                    case 4: await VerAsync(); break;
                    case 5: await CrearAsync(); break;
                    case 6: await EditarAsync(); break;
                    case 7: await EliminarAsync(); break;
                    case 8: await ImportarAsync(); break;
                    case 9: await MigrarAsync(); break;
                    case 10: await ConfiguracionAsync(); break;
                    case 11: await ConsultaMcpAsync(); break;
                }
            }
            catch (ExcepcionApi ex)
            {
                Escribir($"\n✗ {ex.Message}", ConsoleColor.Red);
            }

            Pausa();
        }

        Console.WriteLine("¡Hasta pronto!");
    }

    private void MostrarMenu()
    {
        if (!Console.IsOutputRedirected) Console.Clear();
        Escribir("══════════════════════════════════════════════", ConsoleColor.Cyan);
        Escribir("   GESTIÓN DE VEHÍCULOS · Cliente de consola", ConsoleColor.Cyan);
        Escribir("══════════════════════════════════════════════", ConsoleColor.Cyan);

        var sesion = _api.Sesion;
        Console.WriteLine(sesion is null
            ? "Sesión: sin iniciar"
            : $"Sesión: {sesion.Usuario} (caduca a las {sesion.ExpiraUtc.ToLocalTime():HH:mm})");
        Console.WriteLine($"API: {_api.UrlBase}\n");

        Console.WriteLine("  1. Iniciar sesión");
        Console.WriteLine("  2. Listar vehículos");
        Console.WriteLine("  3. Buscar vehículos (filtros)");
        Console.WriteLine("  4. Ver un vehículo por Id");
        Console.WriteLine("  5. Crear vehículo");
        Console.WriteLine("  6. Editar vehículo");
        Console.WriteLine("  7. Eliminar vehículo");
        Console.WriteLine("  8. Importar CSV de Kaggle");
        Console.WriteLine("  9. Migrar datos de Memoria a MySQL");
        Console.WriteLine(" 10. Ver / cambiar modo de persistencia");
        Console.WriteLine(" 11. Consulta en lenguaje natural (MCP)");
        Console.WriteLine("  0. Salir\n");
    }

    private async Task IniciarSesionAsync()
    {
        var usuario = LeerTexto("Usuario");
        var clave = LeerClave("Contraseña");

        Console.WriteLine("Conectando...");
        var sesion = await _api.LoginAsync(usuario, clave);
        Escribir($"✓ Sesión iniciada. El token caduca a las {sesion.ExpiraUtc.ToLocalTime():HH:mm}.", ConsoleColor.Green);
    }

    private async Task ListarAsync(FiltroVehiculos filtro)
    {
        var pagina = 1;
        while (true)
        {
            var resultado = await _api.ListarAsync(filtro, pagina, TamanoPagina);

            if (!Console.IsOutputRedirected) Console.Clear();
            ImprimirTabla(resultado.Elementos);
            Console.WriteLine($"\n{resultado.Total} vehículos · página {resultado.Pagina} de {Math.Max(1, resultado.TotalPaginas)}");

            if (resultado.TotalPaginas <= 1)
                return;

            var tecla = LeerTexto("[S]iguiente, [A]nterior, [número] ir a página, Intro = volver", obligatorio: false).ToLowerInvariant();
            if (tecla == "s" && pagina < resultado.TotalPaginas) pagina++;
            else if (tecla == "a" && pagina > 1) pagina--;
            else if (int.TryParse(tecla, out var n) && n >= 1 && n <= resultado.TotalPaginas) pagina = n;
            else if (tecla.Length == 0) return;
        }
    }

    private async Task BuscarAsync()
    {
        Console.WriteLine("Deja en blanco los filtros que no quieras usar.");
        var filtro = new FiltroVehiculos
        {
            Texto = NullSiVacio(LeerTexto("Texto libre", obligatorio: false)),
            Marca = NullSiVacio(LeerTexto("Marca", obligatorio: false)),
            PrecioMinimo = LeerDecimal("Precio mínimo", obligatorio: false),
            PrecioMaximo = LeerDecimal("Precio máximo", obligatorio: false),
            AnoMinimo = LeerEntero("Año mínimo", 1900, 2100, obligatorio: false),
            AnoMaximo = LeerEntero("Año máximo", 1900, 2100, obligatorio: false),
            Estado = LeerEstado("Estado (Intro = cualquiera)", obligatorio: false)
        };

        await ListarAsync(filtro);
    }

    private async Task VerAsync()
    {
        var id = LeerEntero("Id del vehículo", 1)!.Value;
        var vehiculo = await _api.ObtenerAsync(id);

        if (vehiculo is null)
            Escribir("No existe ese vehículo.", ConsoleColor.Yellow);
        else
            ImprimirFicha(vehiculo);
    }

    private async Task CrearAsync()
    {
        Console.WriteLine("— Nuevo vehículo —");
        var vehiculo = PedirDatos(new Vehiculo());
        var creado = await _api.CrearAsync(vehiculo);
        Escribir($"✓ Vehículo creado con Id {creado.Id}.", ConsoleColor.Green);
    }

    private async Task EditarAsync()
    {
        var id = LeerEntero("Id del vehículo a editar", 1)!.Value;
        var vehiculo = await _api.ObtenerAsync(id);
        if (vehiculo is null)
        {
            Escribir("No existe ese vehículo.", ConsoleColor.Yellow);
            return;
        }

        Console.WriteLine("Pulsa Intro para dejar el valor actual (entre corchetes).");
        await _api.ActualizarAsync(PedirDatos(vehiculo));
        Escribir("✓ Vehículo actualizado.", ConsoleColor.Green);
    }

    private async Task EliminarAsync()
    {
        var id = LeerEntero("Id del vehículo a eliminar", 1)!.Value;
        var vehiculo = await _api.ObtenerAsync(id);
        if (vehiculo is null)
        {
            Escribir("No existe ese vehículo.", ConsoleColor.Yellow);
            return;
        }

        ImprimirFicha(vehiculo);
        if (!Confirmar("¿Seguro que quieres eliminarlo?"))
            return;

        await _api.EliminarAsync(id);
        Escribir("✓ Vehículo eliminado.", ConsoleColor.Green);
    }

    private async Task ImportarAsync()
    {
        var rutaMuestra = Path.Combine(AppContext.BaseDirectory, "datos", "muestra_kaggle_car_features.csv");
        Console.WriteLine("Ruta del CSV de Kaggle (Intro = archivo de muestra incluido).");
        var ruta = LeerTexto("Archivo", obligatorio: true, valorPorDefecto: rutaMuestra).Trim('"');

        if (!File.Exists(ruta))
        {
            Escribir("No existe ese archivo.", ConsoleColor.Yellow);
            return;
        }

        Console.WriteLine("Destino:  1 = Memoria (DataSet)   2 = MySQL (Entity Framework)");
        var destino = LeerEntero("Opción", 1, 2) == 1 ? ModoPersistencia.Memoria : ModoPersistencia.MySql;

        Console.WriteLine("Importando... (con el dataset completo puede tardar unos segundos)");
        var resultado = await _api.ImportarCsvAsync(ruta, destino);
        ImprimirImportacion(resultado);
    }

    private async Task MigrarAsync()
    {
        if (!Confirmar("Se copiarán TODOS los vehículos de Memoria a MySQL. ¿Continuar?"))
            return;

        Console.WriteLine("Migrando...");
        ImprimirImportacion(await _api.MigrarMemoriaAMySqlAsync());
    }

    private async Task ConfiguracionAsync()
    {
        var config = await _api.ObtenerConfiguracionAsync();
        Console.WriteLine($"Modo de persistencia actual: {config.ModoActual}");
        Console.WriteLine($"MySQL disponible:            {(config.MySqlDisponible ? "sí" : "no  (" + config.ErrorMySql + ")")}");
        Console.WriteLine($"Enrutador MCP:               {config.Enrutador}");
        Console.WriteLine($"Modelo LLM:                  {config.ModeloLlm}");

        if (!Confirmar("\n¿Quieres cambiar el modo de persistencia?"))
            return;

        Console.WriteLine("1 = Memoria (DataSet)   2 = MySQL (Entity Framework)");
        var modo = LeerEntero("Opción", 1, 2) == 1 ? ModoPersistencia.Memoria : ModoPersistencia.MySql;
        config = await _api.CambiarModoAsync(modo);
        Escribir($"✓ Ahora se usa: {config.ModoActual}", ConsoleColor.Green);
    }

    private async Task ConsultaMcpAsync()
    {
        Console.WriteLine("Haz una pregunta sobre los vehículos. Ejemplos:");
        Console.WriteLine("  · ¿Cuántos Toyota hay de menos de 30.000 euros?");
        Console.WriteLine("  · precio medio de BMW");
        Console.WriteLine("  · muéstrame los vehículos vendidos desde 2016");
        var pregunta = LeerTexto("\nPregunta");

        Console.WriteLine("Consultando...");
        var r = await _api.ConsultarMcpAsync(pregunta);

        Console.WriteLine();
        Escribir($"Resuelto por: {r.EnrutadorUsado}" +
                 (r.Herramienta is null ? "" : $"  ·  herramienta MCP: {r.Herramienta}"), ConsoleColor.DarkCyan);
        if (r.Argumentos.Count > 0)
            Escribir("Argumentos: " + string.Join(", ", r.Argumentos.Select(a => $"{a.Key}={a.Value}")), ConsoleColor.DarkCyan);

        Escribir($"\n{r.Respuesta}", ConsoleColor.White);
        if (r.Vehiculos.Count > 0)
        {
            Console.WriteLine();
            ImprimirTabla(r.Vehiculos);
        }
    }

    private static Vehiculo PedirDatos(Vehiculo actual)
    {
        var nuevo = actual.Id == 0;
        return new Vehiculo
        {
            Id = actual.Id,
            Marca = LeerTexto("Marca", valorPorDefecto: nuevo ? null : actual.Marca),
            Modelo = LeerTexto("Modelo", valorPorDefecto: nuevo ? null : actual.Modelo),
            Ano = LeerEntero("Año", 1900, 2100, valorPorDefecto: nuevo ? null : actual.Ano)!.Value,
            Precio = LeerDecimal("Precio (€)", valorPorDefecto: nuevo ? null : actual.Precio)!.Value,
            Estado = LeerEstado("Estado", valorPorDefecto: nuevo ? EstadoVehiculo.Disponible : actual.Estado)!.Value,
            Descripcion = NullSiVacio(LeerTexto("Descripción", obligatorio: false,
                valorPorDefecto: nuevo ? null : actual.Descripcion ?? ""))
        };
    }

    private static void ImprimirTabla(IEnumerable<Vehiculo> vehiculos)
    {
        Console.WriteLine($"{"ID",6}  {"MARCA",-16} {"MODELO",-24} {"AÑO",4}  {"PRECIO",14}  {"ESTADO",-10}");
        Console.WriteLine(new string('─', 82));
        foreach (var v in vehiculos)
            Console.WriteLine($"{v.Id,6}  {Cortar(v.Marca, 16),-16} {Cortar(v.Modelo, 24),-24} {v.Ano,4}  {v.Precio,12:N2} €  {v.Estado,-10}");
    }

    private static void ImprimirFicha(Vehiculo v)
    {
        Console.WriteLine($"\nId:          {v.Id}");
        Console.WriteLine($"Marca:       {v.Marca}");
        Console.WriteLine($"Modelo:      {v.Modelo}");
        Console.WriteLine($"Año:         {v.Ano}");
        Console.WriteLine($"Precio:      {v.Precio:N2} €");
        Console.WriteLine($"Estado:      {v.Estado}");
        Console.WriteLine($"Descripción: {v.Descripcion}");
    }

    private static void ImprimirImportacion(ResultadoImportacion r) =>
        Escribir($"✓ Destino {r.Destino}: {r.FilasLeidas} filas leídas, {r.Importados} importadas, " +
                 $"{r.Descartados} descartadas. Total en {r.Destino}: {r.TotalEnDestino}.", ConsoleColor.Green);

    private static string Cortar(string texto, int maximo) =>
        texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";

    private static string? NullSiVacio(string texto) => string.IsNullOrWhiteSpace(texto) ? null : texto;
}
