using System.Globalization;
using System.Text;
using GestionVehiculos.Dominio.Modelos;

namespace GestionVehiculos.Persistencia.Importacion;

public record ResultadoLecturaCsv(List<Vehiculo> Vehiculos, int FilasLeidas, int FilasDescartadas);

public static class ImportadorCsvVehiculos
{
    private static readonly string[] AliasMarca = ["make", "marca", "brand", "manufacturer", "manufacturer_name"];
    private static readonly string[] AliasModelo = ["model", "modelo", "model_name"];
    private static readonly string[] AliasAno = ["year", "ano", "año", "model_year", "year_produced"];
    private static readonly string[] AliasPrecio = ["msrp", "price", "precio", "selling_price", "price_usd"];
    private static readonly string[] AliasEstado = ["estado", "status"];
    private static readonly string[] AliasDescripcion = ["descripcion", "description"];

    private const int MaxColumnasEnDescripcion = 12;

    public static async Task<ResultadoLecturaCsv> LeerAsync(Stream flujo, CancellationToken cancelacion = default)
    {
        using var lector = new StreamReader(flujo, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var cabecera = await lector.ReadLineAsync(cancelacion)
                       ?? throw new FormatException("El archivo CSV está vacío.");

        // Excel en español suele separar con ";" en vez de ",".
        var separador = cabecera.Contains(';') && !cabecera.Contains(',') ? ';' : ',';
        var cultura = separador == ';' ? CultureInfo.GetCultureInfo("es-ES") : CultureInfo.InvariantCulture;

        var nombresOriginales = DividirLinea(cabecera, separador);
        var columnas = nombresOriginales.Select(Normalizar).ToList();

        var iMarca = BuscarColumna(columnas, AliasMarca);
        var iModelo = BuscarColumna(columnas, AliasModelo);
        var iAno = BuscarColumna(columnas, AliasAno);
        var iPrecio = BuscarColumna(columnas, AliasPrecio);
        var iEstado = BuscarColumna(columnas, AliasEstado);
        var iDescripcion = BuscarColumna(columnas, AliasDescripcion);

        if (iMarca < 0 || iModelo < 0 || iAno < 0 || iPrecio < 0)
            throw new FormatException(
                "El CSV debe tener columnas de marca, modelo, año y precio " +
                "(por ejemplo Make, Model, Year y MSRP). Columnas encontradas: " +
                string.Join(", ", nombresOriginales));

        int[] usadas = [iMarca, iModelo, iAno, iPrecio, iEstado, iDescripcion];
        var columnasExtra = Enumerable.Range(0, columnas.Count)
            .Where(i => !usadas.Contains(i))
            .Take(MaxColumnasEnDescripcion)
            .ToList();

        var vehiculos = new List<Vehiculo>();
        int leidas = 0, descartadas = 0;

        string? linea;
        while ((linea = await lector.ReadLineAsync(cancelacion)) is not null)
        {
            if (string.IsNullOrWhiteSpace(linea))
                continue;

            leidas++;
            var campos = DividirLinea(linea, separador);

            var vehiculo = CrearVehiculo(campos, iMarca, iModelo, iAno, iPrecio, iEstado, iDescripcion,
                                         columnasExtra, nombresOriginales, cultura);
            if (vehiculo is null)
                descartadas++;
            else
                vehiculos.Add(vehiculo);
        }

        return new ResultadoLecturaCsv(vehiculos, leidas, descartadas);
    }

    private static Vehiculo? CrearVehiculo(List<string> campos, int iMarca, int iModelo, int iAno, int iPrecio,
        int iEstado, int iDescripcion, List<int> columnasExtra, List<string> nombres, CultureInfo cultura)
    {
        string Campo(int i) => i >= 0 && i < campos.Count ? campos[i].Trim() : string.Empty;

        var marca = Campo(iMarca);
        var modelo = Campo(iModelo);

        if (marca.Length == 0 || modelo.Length == 0)
            return null;
        if (!int.TryParse(Campo(iAno), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ano) || ano is < 1900 or > 2100)
            return null;
        if (!TryLeerPrecio(Campo(iPrecio), cultura, out var precio) || precio is < 0 or > 10_000_000)
            return null;

        var descripcion = iDescripcion >= 0
            ? Campo(iDescripcion)
            : string.Join("; ", columnasExtra
                .Where(i => Campo(i).Length > 0 && !Campo(i).Equals("N/A", StringComparison.OrdinalIgnoreCase))
                .Select(i => $"{nombres[i]}: {Campo(i)}"));

        return new Vehiculo
        {
            Marca = Recortar(marca, 50),
            Modelo = Recortar(modelo, 80),
            Ano = ano,
            Precio = precio,
            Estado = LeerEstado(Campo(iEstado)),
            Descripcion = descripcion.Length == 0 ? null : Recortar(descripcion, 500)
        };
    }

    private static bool TryLeerPrecio(string texto, CultureInfo cultura, out decimal precio)
    {
        var limpio = texto.Replace("$", "").Replace("€", "").Replace(" ", "");
        return decimal.TryParse(limpio, NumberStyles.Number, cultura, out precio);
    }

    private static EstadoVehiculo LeerEstado(string texto)
    {
        var t = texto.Replace(" ", "").ToLowerInvariant();
        return t switch
        {
            "reservado" or "reserved" => EstadoVehiculo.Reservado,
            "vendido" or "sold" => EstadoVehiculo.Vendido,
            "entaller" or "taller" or "repair" => EstadoVehiculo.EnTaller,
            _ => EstadoVehiculo.Disponible
        };
    }

    private static string Recortar(string texto, int maximo) =>
        texto.Length <= maximo ? texto : texto[..maximo];

    private static string Normalizar(string nombreColumna) =>
        nombreColumna.Trim().Trim('﻿').ToLowerInvariant().Replace(' ', '_');

    private static int BuscarColumna(List<string> columnas, string[] alias) =>
        columnas.FindIndex(alias.Contains);

    public static List<string> DividirLinea(string linea, char separador = ',')
    {
        var campos = new List<string>();
        var actual = new StringBuilder();
        var dentroDeComillas = false;

        for (var i = 0; i < linea.Length; i++)
        {
            var c = linea[i];

            if (c == '"')
            {
                if (dentroDeComillas && i + 1 < linea.Length && linea[i + 1] == '"')
                {
                    actual.Append('"');
                    i++;
                }
                else
                {
                    dentroDeComillas = !dentroDeComillas;
                }
            }
            else if (c == separador && !dentroDeComillas)
            {
                campos.Add(actual.ToString());
                actual.Clear();
            }
            else
            {
                actual.Append(c);
            }
        }

        campos.Add(actual.ToString());
        return campos;
    }
}
