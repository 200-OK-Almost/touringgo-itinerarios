using Itinerario.Application.DTOs;
using Itinerario.Application.Services;

namespace Itinerario.UnitTests.Services;

public class PreferenciasUsuarioResolverTests
{
    [Fact]
    public void ResolverCategorias_ConCategoriasSolicitadas_LasRetornaDirectamente()
    {
        var solicitadas = new[] { "bares_vermu", "gastronomia_clasica" };
        var perfil = new PerfilViajeroDto
        {
            Categorias = new[]
            {
                new CategoriaAfinidadDto { Codigo = "cafe_especialidad", Afinidad = 100 },
                new CategoriaAfinidadDto { Codigo = "museos_galerias", Afinidad = 90 }
            }
        };

        var resultado = PreferenciasUsuarioResolver.ResolverCategorias(solicitadas, perfil);

        Assert.Equal(solicitadas, resultado);
    }

    [Fact]
    public void ResolverCategorias_Vacias_TomaEntreDosYCuatroDeMayorAfinidad()
    {
        var perfil = new PerfilViajeroDto
        {
            Categorias = new[]
            {
                new CategoriaAfinidadDto { Codigo = "cat_1", Afinidad = 10 },
                new CategoriaAfinidadDto { Codigo = "cat_5", Afinidad = 50 },
                new CategoriaAfinidadDto { Codigo = "cat_3", Afinidad = 30 },
                new CategoriaAfinidadDto { Codigo = "cat_4", Afinidad = 40 },
                new CategoriaAfinidadDto { Codigo = "cat_2", Afinidad = 20 }
            }
        };

        var resultado = PreferenciasUsuarioResolver.ResolverCategorias(Array.Empty<string>(), perfil);

        Assert.Equal(new[] { "cat_5", "cat_4", "cat_3", "cat_2" }, resultado);
    }

    [Fact]
    public void ResolverCategorias_PerfilConMenosDeDos_UsaFallbackSiExiste()
    {
        var perfil = new PerfilViajeroDto
        {
            Categorias = new[]
            {
                new CategoriaAfinidadDto { Codigo = "cat_1", Afinidad = 10 }
            }
        };
        var fallback = new[] { "museos_galerias", "librerias_diseno" };

        var resultado = PreferenciasUsuarioResolver.ResolverCategorias(null, perfil, fallback);

        Assert.Equal(fallback, resultado);
    }

    [Fact]
    public void ResolverCategorias_SinPerfilNiFallback_UsaPorDefecto()
    {
        var resultado = PreferenciasUsuarioResolver.ResolverCategorias(Array.Empty<string>(), null);

        Assert.Equal(new[] { "cafe_especialidad", "parques_aire_libre" }, resultado);
    }
}
