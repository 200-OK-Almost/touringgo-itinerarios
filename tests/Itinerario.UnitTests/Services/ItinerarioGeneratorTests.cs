using Itinerario.Application.DTOs;
using Itinerario.Application.Interfaces;
using Itinerario.Application.Services;
using Itinerario.Domain.Entities;
using Itinerario.Domain.Enums;

namespace Itinerario.UnitTests.Services;

public class ItinerarioGeneratorTests
{
    [Fact]
    public void Generar_DiaCompleto_GeneraHastaCuatroParadas()
    {
        var viaje = CrearViaje(AlcanceTemporal.DiaCompleto);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar(),
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator().Generar(viaje, lugares);

        Assert.Equal(4, paradas.Count);
    }

    [Fact]
    public void Generar_TardeNoche_GeneraHastaDosParadas()
    {
        var viaje = CrearViaje(AlcanceTemporal.TardeNoche);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar(),
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator().Generar(viaje, lugares);

        Assert.Equal(2, paradas.Count);
    }

    [Fact]
    public void Generar_AsignaTurnosEnOrdenDelDia()
    {
        var viaje = CrearViaje(AlcanceTemporal.DiaCompleto);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator().Generar(viaje, lugares).ToList();

        Assert.Equal(3, paradas.Count);
        Assert.Equal(Turno.Manana, paradas[0].Turno);
        Assert.Equal(Turno.Mediodia, paradas[1].Turno);
        Assert.Equal(Turno.Tarde, paradas[2].Turno);
    }

    [Fact]
    public void Generar_ExcluyeLugaresFueraDelPresupuesto()
    {
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.Economico);
        var lugares = new[]
        {
            CrearLugar(NivelPresupuesto.Economico),
            CrearLugar(NivelPresupuesto.Equilibrado),
            CrearLugar(NivelPresupuesto.SinRestricciones)
        };

        var paradas = CrearGenerator().Generar(viaje, lugares);

        var unica = Assert.Single(paradas);
        Assert.Equal(Turno.Manana, unica.Turno);
    }

    [Fact]
    public void Generar_SinCandidatosDentroDelLimiteDeCuadras_DevuelveVacio()
    {
        var viaje = CrearViaje(
            limiteCuadras: 4,
            latitudPartida: -34.58m,
            longitudPartida: -58.42m);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator(metrosEntreLugares: 500).Generar(viaje, lugares);

        Assert.Empty(paradas);
    }

    [Fact]
    public void Generar_UsaElOrigenDelDia_SiSeProporciona()
    {
        var viaje = CrearViaje(limiteCuadras: 4);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator(metrosEntreLugares: 500)
            .Generar(viaje, lugares, -34.58m, -58.42m);

        Assert.Empty(paradas);
    }

    [Fact]
    public void Generar_SinOrigenDelDiaYUsarOrigenDelViajeFalse_NoUsaElOrigenDelViaje()
    {
        var viaje = CrearViaje(
            limiteCuadras: 4,
            latitudPartida: -34.58m,
            longitudPartida: -58.42m);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar()
        };

        var conOrigenDelViaje = CrearGenerator(metrosEntreLugares: 500)
            .Generar(viaje, lugares, null, null, usarOrigenDelViaje: true);
        var sinOrigenDelViaje = CrearGenerator(metrosEntreLugares: 500)
            .Generar(viaje, lugares, null, null, usarOrigenDelViaje: false);

        Assert.Empty(conOrigenDelViaje);
        Assert.NotEmpty(sinOrigenDelViaje);
    }

    [Fact]
    public void Generar_ConLimiteDeCuadrasSuficiente_GeneraParadas()
    {
        var viaje = CrearViaje(
            limiteCuadras: 10,
            latitudPartida: -34.58m,
            longitudPartida: -58.42m);
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator(metrosEntreLugares: 500).Generar(viaje, lugares);

        Assert.Equal(2, paradas.Count);
    }

    [Fact]
    public void Generar_SinLugares_DevuelveVacio()
    {
        var viaje = CrearViaje();

        var paradas = CrearGenerator().Generar(viaje, Array.Empty<LugarCandidatoDto>());

        Assert.Empty(paradas);
    }

    [Fact]
    public void Generar_MarcaElOrigenDeLasParadasComoIa()
    {
        var viaje = CrearViaje();
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator().Generar(viaje, lugares);

        Assert.All(paradas, parada => Assert.Equal(OrigenParada.Ia, parada.OrigenParada));
    }

    [Fact]
    public void Generar_NoRepiteLugares()
    {
        var viaje = CrearViaje();
        var lugares = new[]
        {
            CrearLugar(),
            CrearLugar(),
            CrearLugar(),
            CrearLugar()
        };

        var paradas = CrearGenerator().Generar(viaje, lugares);

        Assert.Equal(paradas.Count, paradas.Select(p => p.LugarId).Distinct().Count());
    }

    [Fact]
    public void Generar_RespetaLaCategoriaDeCadaTurno()
    {
        var viaje = CrearViaje(AlcanceTemporal.DiaCompleto);
        var cafe = CrearLugar(
            NivelPresupuesto.SinRestricciones,
            "cafe_especialidad");
        var restaurante = CrearLugar(
            NivelPresupuesto.SinRestricciones,
            "gastronomia_clasica");
        var bar = CrearLugar(
            NivelPresupuesto.SinRestricciones,
            "bares_vermu");
        var cocteleria = CrearLugar(
            NivelPresupuesto.SinRestricciones,
            "cocteleria_autor");

        var paradas = CrearGenerator()
            .Generar(viaje, new[] { cafe, restaurante, bar, cocteleria })
            .ToList();

        Assert.Equal(4, paradas.Count);
        Assert.Equal(Turno.Manana, paradas[0].Turno);
        Assert.Equal(cafe.Id, paradas[0].LugarId);
        Assert.Equal(Turno.Mediodia, paradas[1].Turno);
        Assert.Equal(restaurante.Id, paradas[1].LugarId);
        Assert.Equal(Turno.Tarde, paradas[2].Turno);
        Assert.Equal(bar.Id, paradas[2].LugarId);
        Assert.Equal(Turno.Noche, paradas[3].Turno);
        Assert.Equal(cocteleria.Id, paradas[3].LugarId);
    }

    [Fact]
    public void Generar_SinCandidatosCompatibles_UsaCualquierLugar()
    {
        var viaje = CrearViaje(AlcanceTemporal.DiaCompleto);
        var lugares = new[]
        {
            CrearLugar(NivelPresupuesto.SinRestricciones, "museos_galerias"),
            CrearLugar(NivelPresupuesto.SinRestricciones, "museos_galerias"),
            CrearLugar(NivelPresupuesto.SinRestricciones, "museos_galerias"),
            CrearLugar(NivelPresupuesto.SinRestricciones, "museos_galerias")
        };

        var paradas = CrearGenerator().Generar(viaje, lugares);

        Assert.Equal(4, paradas.Count);
    }

    private static ItinerarioGenerator CrearGenerator(double metrosEntreLugares = 100)
        => new(new GeoFalso(metrosEntreLugares));

    private static Viaje CrearViaje(
        AlcanceTemporal alcance = AlcanceTemporal.DiaCompleto,
        NivelPresupuesto presupuesto = NivelPresupuesto.SinRestricciones,
        RitmoCaminata ritmo = RitmoCaminata.Activo,
        short? limiteCuadras = null,
        decimal? latitudPartida = null,
        decimal? longitudPartida = null)
        => Viaje.Crear(
            Guid.NewGuid(),
            new DatosViaje(
                "Viaje de prueba",
                TipoViaje.Solo,
                BarrioCaba.Palermo,
                alcance,
                null,
                null,
                presupuesto,
                ritmo,
                limiteCuadras,
                TipoPuntoPartida.NodoUrbano,
                null,
                null,
                null,
                latitudPartida,
                longitudPartida),
            Guid.NewGuid(),
            "CODIGO1234",
            new[] { "cafe_especialidad", "museos_galerias" },
            null);

    private static LugarCandidatoDto CrearLugar(
        NivelPresupuesto nivel = NivelPresupuesto.Economico,
        params string[] categorias)
        => new()
        {
            Id = Guid.NewGuid(),
            Nombre = "Lugar de prueba",
            Latitud = -34.58m,
            Longitud = -58.42m,
            NivelPrecio = nivel,
            EsAireLibre = false,
            DuracionSugeridaMinutos = 60,
            Categorias = categorias
        };

    private sealed class GeoFalso : IGeoCalculator
    {
        private readonly double _metros;

        public GeoFalso(double metros)
        {
            _metros = metros;
        }

        public double DistanciaMetros(double latitud1, double longitud1, double latitud2, double longitud2)
            => _metros;

        public int Cuadras(double metros)
            => (int)Math.Round(metros / 100, MidpointRounding.AwayFromZero);

        public int MinutosAPie(double metros)
            => (int)Math.Round(metros / 80, MidpointRounding.AwayFromZero);
    }
}
