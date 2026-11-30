using Itinerario.Application.DTOs;

namespace Itinerario.Application.Services;

public static class PreferenciasUsuarioResolver
{
    private static readonly string[] CategoriasPorDefecto =
    {
        "cafe_especialidad",
        "parques_aire_libre"
    };

    public static IReadOnlyCollection<string> ResolverCategorias(
        IReadOnlyCollection<string>? categoriasSolicitadas,
        PerfilViajeroDto? perfil,
        IReadOnlyCollection<string>? fallback = null)
    {
        if (categoriasSolicitadas is { Count: > 0 })
        {
            return categoriasSolicitadas;
        }

        var topPerfil = ObtenerTopCategoriasPerfil(perfil);
        if (topPerfil.Count >= 2)
        {
            return topPerfil;
        }

        if (fallback is { Count: > 0 })
        {
            return fallback;
        }

        return CategoriasPorDefecto;
    }

    public static IReadOnlyCollection<string> ObtenerTopCategoriasPerfil(PerfilViajeroDto? perfil, int min = 2, int max = 4)
    {
        if (perfil?.Categorias is null || perfil.Categorias.Count == 0)
        {
            return Array.Empty<string>();
        }

        var top = perfil.Categorias
            .Where(c => !string.IsNullOrWhiteSpace(c.Codigo))
            .OrderByDescending(c => c.Afinidad)
            .Select(c => c.Codigo)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .ToList();

        return top.Count >= min ? top : Array.Empty<string>();
    }
}
