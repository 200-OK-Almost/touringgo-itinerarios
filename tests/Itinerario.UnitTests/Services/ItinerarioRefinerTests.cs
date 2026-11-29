using Itinerario.Application.DTOs;
using Itinerario.Application.Interfaces;
using Itinerario.Application.Services;
using Itinerario.Domain.Entities;
using Itinerario.Domain.Enums;
using ItinerarioEntity = Itinerario.Domain.Entities.Itinerario;

namespace Itinerario.UnitTests.Services;

public class ItinerarioRefinerTests
{
    [Fact]
    public void Refinar_MasEconomico_SwapeaPorElMasBarato()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.SinRestricciones);
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var baratoId = Guid.NewGuid();
        var equilibradoId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, precio: NivelPresupuesto.SinRestricciones));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: equilibradoId, precio: NivelPresupuesto.Equilibrado),
            CrearLugar(id: baratoId, precio: NivelPresupuesto.Economico)
        };

        refiner.Refinar(TipoRefinamiento.MasEconomico, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(baratoId, itinerario.Paradas.Single().LugarId);
        Assert.Equal(OrigenParada.Refinamiento, itinerario.Paradas.Single().OrigenParada);
        Assert.DoesNotContain(disponibles, l => l.Id == baratoId);
        Assert.Contains(disponibles, l => l.Id == actualId);
    }

    [Fact]
    public void Refinar_MasEconomico_NoSwapeaSiNoHayMasBarato()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, precio: NivelPresupuesto.Economico));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(precio: NivelPresupuesto.Equilibrado)
        };

        refiner.Refinar(TipoRefinamiento.MasEconomico, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(actualId, itinerario.Paradas.Single().LugarId);
        Assert.Equal(OrigenParada.Ia, itinerario.Paradas.Single().OrigenParada);
    }

    [Fact]
    public void Refinar_ReducirCaminata_SwapeaPorElMasCercano()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje, latitudOrigen: 0m, longitudOrigen: 0m);
        var actualId = Guid.NewGuid();
        var cercanoId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, latitud: 0.01m, longitud: 0m));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: cercanoId, latitud: 0.005m, longitud: 0m)
        };

        refiner.Refinar(TipoRefinamiento.ReducirCaminata, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(cercanoId, itinerario.Paradas.Single().LugarId);
        Assert.Equal(OrigenParada.Refinamiento, itinerario.Paradas.Single().OrigenParada);
        Assert.True(itinerario.Paradas.Single().DistanciaMetrosDesdeAnterior < 1000);
    }

    [Fact]
    public void Refinar_ReducirCaminata_NoSwapeaSiActualEsElMasCercano()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje, latitudOrigen: 0m, longitudOrigen: 0m);
        var actualId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, latitud: 0.001m, longitud: 0m));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(latitud: 0.01m, longitud: 0m)
        };

        refiner.Refinar(TipoRefinamiento.ReducirCaminata, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(actualId, itinerario.Paradas.Single().LugarId);
        Assert.Equal(OrigenParada.Ia, itinerario.Paradas.Single().OrigenParada);
    }

    [Fact]
    public void Refinar_MasAireLibre_SwapeaParadaCerradaPorAireLibre()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var aireLibreId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, aireLibre: false));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: aireLibreId, aireLibre: true)
        };

        refiner.Refinar(TipoRefinamiento.MasAireLibre, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(aireLibreId, itinerario.Paradas.Single().LugarId);
        Assert.Equal(OrigenParada.Refinamiento, itinerario.Paradas.Single().OrigenParada);
    }

    [Fact]
    public void Refinar_MasAireLibre_NoSwapeaSiActualYaEsAireLibre()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, aireLibre: true));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(aireLibre: true)
        };

        refiner.Refinar(TipoRefinamiento.MasAireLibre, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(actualId, itinerario.Paradas.Single().LugarId);
        Assert.Equal(OrigenParada.Ia, itinerario.Paradas.Single().OrigenParada);
    }

    [Fact]
    public void Refinar_DevuelveElLugarReemplazadoAlPool()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.SinRestricciones);
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var candidatoId = Guid.NewGuid();

        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana, orden: 1));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, precio: NivelPresupuesto.Equilibrado));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: candidatoId, precio: NivelPresupuesto.Economico)
        };

        refiner.Refinar(TipoRefinamiento.MasEconomico, itinerario, lugaresActuales, disponibles, viaje);

        Assert.Equal(candidatoId, itinerario.Paradas.Single().LugarId);
        Assert.Contains(disponibles, l => l.Id == actualId);
    }

    [Fact]
    public void Refinar_MasEconomico_RespetaLaCategoriaDelTurno()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.SinRestricciones);
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var barId = Guid.NewGuid();
        var cafeId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(
                id: actualId,
                precio: NivelPresupuesto.SinRestricciones,
                categorias: new[] { "cafe_especialidad" }));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(
                id: barId,
                precio: NivelPresupuesto.Economico,
                categorias: new[] { "bares_vermu" }),
            CrearLugar(
                id: cafeId,
                precio: NivelPresupuesto.Economico,
                categorias: new[] { "cafe_especialidad" })
        };

        refiner.Refinar(
            TipoRefinamiento.MasEconomico,
            itinerario,
            lugaresActuales,
            disponibles,
            viaje);

        Assert.Equal(cafeId, itinerario.Paradas.Single().LugarId);
        Assert.Contains(disponibles, lugar => lugar.Id == barId);
    }

    [Fact]
    public void Refinar_SinCategoriaCompatible_UsaCualquierCandidato()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.SinRestricciones);
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var barId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Mediodia));

        var lugaresActuales = LugaresPorId(
            CrearLugar(
                id: actualId,
                precio: NivelPresupuesto.SinRestricciones,
                categorias: new[] { "gastronomia_clasica" }));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(
                id: barId,
                precio: NivelPresupuesto.Economico,
                categorias: new[] { "bares_vermu" })
        };

        refiner.Refinar(
            TipoRefinamiento.MasEconomico,
            itinerario,
            lugaresActuales,
            disponibles,
            viaje);

        Assert.Equal(barId, itinerario.Paradas.Single().LugarId);
    }

    [Fact]
    public void Proponer_MasEconomico_DevuelveCambioSinMutar()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.SinRestricciones);
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var baratoId = Guid.NewGuid();
        var parada = CrearParada(actualId, Turno.Manana);
        itinerario.Paradas.Add(parada);

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, precio: NivelPresupuesto.SinRestricciones));
        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: baratoId, precio: NivelPresupuesto.Economico)
        };

        var cambios = refiner.Proponer(
            TipoRefinamiento.MasEconomico,
            itinerario,
            lugaresActuales,
            disponibles,
            viaje);

        var cambio = Assert.Single(cambios);
        Assert.Equal(parada.Id, cambio.ParadaId);
        Assert.Equal(actualId, cambio.LugarActualId);
        Assert.Equal(baratoId, cambio.LugarNuevoId);
        Assert.Equal((short)3, cambio.NivelPrecioActual);
        Assert.Equal((short)1, cambio.NivelPrecioNuevo);

        Assert.Equal(actualId, parada.LugarId);
        Assert.Equal(OrigenParada.Ia, parada.OrigenParada);
        Assert.Single(disponibles);
        Assert.Equal(baratoId, disponibles[0].Id);
    }

    [Fact]
    public void Proponer_ReducirCaminata_CalculaDistancias()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje, latitudOrigen: 0m, longitudOrigen: 0m);
        var actualId = Guid.NewGuid();
        var cercanoId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, latitud: 0.01m, longitud: 0m));
        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: cercanoId, latitud: 0.005m, longitud: 0m)
        };

        var cambio = Assert.Single(refiner.Proponer(
            TipoRefinamiento.ReducirCaminata,
            itinerario,
            lugaresActuales,
            disponibles,
            viaje));

        Assert.Equal(1000, cambio.DistanciaActualMetros);
        Assert.Equal(500, cambio.DistanciaNuevaMetros);
    }

    [Fact]
    public void Proponer_SinMejora_DevuelveVacio()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje();
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, precio: NivelPresupuesto.Economico));
        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(precio: NivelPresupuesto.Equilibrado)
        };

        var cambios = refiner.Proponer(
            TipoRefinamiento.MasEconomico,
            itinerario,
            lugaresActuales,
            disponibles,
            viaje);

        Assert.Empty(cambios);
    }

    [Fact]
    public void Proponer_CoincideConRefinar()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(presupuesto: NivelPresupuesto.SinRestricciones);
        var itinerario = CrearItinerario(viaje);
        var actualId = Guid.NewGuid();
        var baratoId = Guid.NewGuid();
        itinerario.Paradas.Add(CrearParada(actualId, Turno.Manana));

        var lugaresActuales = LugaresPorId(
            CrearLugar(id: actualId, precio: NivelPresupuesto.SinRestricciones));
        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(id: baratoId, precio: NivelPresupuesto.Economico)
        };

        var cambio = Assert.Single(refiner.Proponer(
            TipoRefinamiento.MasEconomico,
            itinerario,
            lugaresActuales,
            disponibles.ToList(),
            viaje));

        refiner.Refinar(
            TipoRefinamiento.MasEconomico,
            itinerario,
            lugaresActuales,
            disponibles,
            viaje);

        Assert.Equal(cambio.LugarNuevoId, itinerario.Paradas.Single().LugarId);
    }

    [Fact]
    public void SugerirTurnosLibres_RespetaLaCategoriaDelTurno()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(alcance: AlcanceTemporal.DiaCompleto);
        var itinerario = CrearItinerario(viaje);
        var cafeId = Guid.NewGuid();
        var restauranteId = Guid.NewGuid();
        var barId = Guid.NewGuid();
        var cocteleriaId = Guid.NewGuid();

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(
                id: cafeId,
                precio: NivelPresupuesto.Equilibrado,
                categorias: new[] { "cafe_especialidad" }),
            CrearLugar(
                id: restauranteId,
                precio: NivelPresupuesto.Equilibrado,
                categorias: new[] { "gastronomia_clasica" }),
            CrearLugar(
                id: barId,
                precio: NivelPresupuesto.Equilibrado,
                categorias: new[] { "bares_vermu" }),
            CrearLugar(
                id: cocteleriaId,
                precio: NivelPresupuesto.Equilibrado,
                categorias: new[] { "cocteleria_autor" })
        };

        var sugerencias = refiner.SugerirTurnosLibres(
            itinerario,
            disponibles,
            viaje);

        Assert.Equal(4, sugerencias.Count);
        Assert.Equal(
            cafeId,
            sugerencias.Single(s => s.Turno == Turno.Manana).LugarId);
        Assert.Equal(
            restauranteId,
            sugerencias.Single(s => s.Turno == Turno.Mediodia).LugarId);
        Assert.Equal(
            barId,
            sugerencias.Single(s => s.Turno == Turno.Tarde).LugarId);
        Assert.Equal(
            cocteleriaId,
            sugerencias.Single(s => s.Turno == Turno.Noche).LugarId);
    }

    [Fact]
    public void SugerirTurnosLibres_CreaSugerenciaParaCadaTurnoVacio()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(alcance: AlcanceTemporal.DiaCompleto);
        var itinerario = CrearItinerario(viaje);
        itinerario.Paradas.Add(CrearParada(Guid.NewGuid(), Turno.Manana));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(precio: NivelPresupuesto.Economico),
            CrearLugar(precio: NivelPresupuesto.Economico),
            CrearLugar(precio: NivelPresupuesto.Economico)
        };

        var sugerencias = refiner.SugerirTurnosLibres(itinerario, disponibles, viaje);

        Assert.Equal(3, sugerencias.Count);
        Assert.Contains(sugerencias, s => s.Turno == Turno.Mediodia);
        Assert.Contains(sugerencias, s => s.Turno == Turno.Tarde);
        Assert.Contains(sugerencias, s => s.Turno == Turno.Noche);
        Assert.All(sugerencias, s => Assert.Equal(OrigenParada.SugerenciaHueco, s.OrigenParada));
        Assert.All(sugerencias, s => Assert.Equal(itinerario.Id, s.ItinerarioId));
        Assert.Empty(disponibles);
    }

    [Fact]
    public void SugerirTurnosLibres_RespetaPresupuesto()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(alcance: AlcanceTemporal.DiaCompleto, presupuesto: NivelPresupuesto.Economico);
        var itinerario = CrearItinerario(viaje);
        itinerario.Paradas.Add(CrearParada(Guid.NewGuid(), Turno.Manana));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(precio: NivelPresupuesto.Equilibrado)
        };

        var sugerencias = refiner.SugerirTurnosLibres(itinerario, disponibles, viaje);

        Assert.Empty(sugerencias);
        Assert.Single(disponibles);
    }

    [Fact]
    public void SugerirTurnosLibres_NoSugiereParaTurnosOcupados()
    {
        var refiner = CrearRefiner();
        var viaje = CrearViaje(alcance: AlcanceTemporal.MananaAlmuerzo);
        var itinerario = CrearItinerario(viaje);
        itinerario.Paradas.Add(CrearParada(Guid.NewGuid(), Turno.Manana));
        itinerario.Paradas.Add(CrearParada(Guid.NewGuid(), Turno.Mediodia));

        var disponibles = new List<LugarCandidatoDto>
        {
            CrearLugar(),
            CrearLugar(),
            CrearLugar()
        };

        var sugerencias = refiner.SugerirTurnosLibres(itinerario, disponibles, viaje);

        Assert.Empty(sugerencias);
        Assert.Equal(3, disponibles.Count);
    }

    private static ItinerarioRefiner CrearRefiner() => new(new GeoFalsoVariable());

    private static Viaje CrearViaje(
        AlcanceTemporal alcance = AlcanceTemporal.DiaCompleto,
        NivelPresupuesto presupuesto = NivelPresupuesto.SinRestricciones)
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
                RitmoCaminata.Activo,
                null,
                TipoPuntoPartida.NodoUrbano,
                null,
                null,
                null,
                0m,
                0m),
            Guid.NewGuid(),
            "CODIGO1234",
            new[] { "cafe_especialidad", "museos_galerias" },
            null);

    private static ItinerarioEntity CrearItinerario(
        Viaje viaje,
        short numeroDia = 1,
        decimal latitudOrigen = -34.58m,
        decimal longitudOrigen = -58.42m)
        => new()
        {
            Id = Guid.NewGuid(),
            ViajeId = viaje.Id,
            NumeroDia = numeroDia,
            Fecha = new DateOnly(2026, 10, 19),
            OrigenTipo = TipoPuntoPartida.NodoUrbano,
            OrigenDescripcion = "Origen",
            OrigenLatitud = latitudOrigen,
            OrigenLongitud = longitudOrigen,
            Paradas = new List<ParadaItinerario>()
        };

    private static ParadaItinerario CrearParada(
        Guid lugarId,
        Turno turno,
        short orden = 1)
        => new()
        {
            Id = Guid.NewGuid(),
            LugarId = lugarId,
            Turno = turno,
            OrdenParada = orden,
            HoraInicio = new TimeOnly(9, 0),
            DuracionMinutos = 60,
            DistanciaMetrosDesdeAnterior = 1000,
            CuadrasDesdeAnterior = 10,
            MinutosAPieDesdeAnterior = 12,
            OrigenParada = OrigenParada.Ia,
            FechaCreacion = DateTimeOffset.UtcNow
        };

    private static LugarCandidatoDto CrearLugar(
        Guid? id = null,
        NivelPresupuesto precio = NivelPresupuesto.Economico,
        bool aireLibre = false,
        decimal latitud = -34.58m,
        decimal longitud = -58.42m,
        short duracionMinutos = 60,
        params string[] categorias)
        => new()
        {
            Id = id ?? Guid.NewGuid(),
            Nombre = "Lugar",
            Latitud = latitud,
            Longitud = longitud,
            NivelPrecio = precio,
            EsAireLibre = aireLibre,
            DuracionSugeridaMinutos = duracionMinutos,
            Categorias = categorias
        };

    private static IReadOnlyDictionary<Guid, LugarCandidatoDto> LugaresPorId(params LugarCandidatoDto[] lugares)
        => lugares.ToDictionary(l => l.Id);

    private sealed class GeoFalsoVariable : IGeoCalculator
    {
        private const double Escala = 100_000;

        public double DistanciaMetros(double latitud1, double longitud1, double latitud2, double longitud2)
        {
            var dLat = latitud2 - latitud1;
            var dLon = longitud2 - longitud1;
            return Math.Sqrt(dLat * dLat + dLon * dLon) * Escala;
        }

        public int Cuadras(double metros)
            => (int)Math.Round(metros / 100, MidpointRounding.AwayFromZero);

        public int MinutosAPie(double metros)
            => (int)Math.Round(metros / 80, MidpointRounding.AwayFromZero);
    }
}
