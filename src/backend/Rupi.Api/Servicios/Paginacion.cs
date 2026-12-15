using Microsoft.EntityFrameworkCore;

namespace Rupi.Api.Servicios;

public record ListaPaginada<T>(IReadOnlyList<T> Items, int Total, int Pagina, int Tamano);

/// <summary>Paginación común a toda lista: tamaño por defecto 20 y tope 100, para que nadie pida la tabla entera (robustez).</summary>
public static class Paginacion
{
    public const int TamanoPorDefecto = 20;
    public const int TamanoMaximo = 100;
    public const int PaginaMaxima = 1_000_000;

    /// <summary>Interpreta los parámetros del pedido. Página inválida: error con mensaje. Tamaño fuera de rango: se acota.</summary>
    public static (int Pagina, int Tamano, string? Error) Leer(string? pagina, string? tamano)
    {
        var p = 1;
        if (pagina is not null && (!int.TryParse(pagina, out p) || p < 1 || p > PaginaMaxima))
            return (1, TamanoPorDefecto, "La página debe ser un número entero mayor o igual a 1");
        var t = TamanoPorDefecto;
        if (tamano is not null)
        {
            if (!int.TryParse(tamano, out t)) return (p, TamanoPorDefecto, "El tamaño de página debe ser un número entero");
            t = Math.Clamp(t, 1, TamanoMaximo);
        }
        return (p, t, null);
    }

    /// <summary>Texto del buscador como patrón de ILIKE: sin espacios de los bordes, tope de 100 caracteres y los comodines (% _ \) tomados como texto. Vacío: null (sin filtro).</summary>
    public static string? Patron(string? buscar)
    {
        var q = buscar?.Trim();
        if (string.IsNullOrEmpty(q)) return null;
        if (q.Length > 100) q = q[..100];
        return "%" + q.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    }

    /// <summary>Cuenta, salta y toma sobre una consulta ya ordenada (el orden es obligatorio para que las páginas sean estables) y recién ahí proyecta.</summary>
    public static async Task<ListaPaginada<R>> Paginar<T, R>(IOrderedQueryable<T> consulta,
        System.Linq.Expressions.Expression<Func<T, R>> proyeccion, int pagina, int tamano)
    {
        var total = await consulta.CountAsync();
        // Una página más allá de la última se limita a la última (con 0 resultados, la 1): nunca una lista vacía engañosa.
        pagina = Math.Min(pagina, Math.Max(1, (int)Math.Ceiling(total / (double)tamano)));
        var items = await consulta.Skip((pagina - 1) * tamano).Take(tamano).Select(proyeccion).ToListAsync();
        return new ListaPaginada<R>(items, total, pagina, tamano);
    }
}
