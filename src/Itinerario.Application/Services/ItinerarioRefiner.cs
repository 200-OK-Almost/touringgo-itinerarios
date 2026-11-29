using Itinerario.Application.DTOs;
using Itinerario.Application.Interfaces;
using Itinerario.Domain.Entities;
using Itinerario.Domain.Enums;
using ItinerarioEntity = Itinerario.Domain.Entities.Itinerario;

namespace Itinerario.Application.Services;

public class ItinerarioRefiner : IItinerarioRefiner
{
    private readonly IGeoCalculator _geo;

    public ItinerarioRefiner(IGeoCalculator geo)
    {
        _geo = geo;
    }

    public bool Refinar(
        TipoRefinamiento tipo,
        ItinerarioEntity itinerario,
        IReadOnlyDictionary<Guid, LugarCandidatoDto> lugaresActuales,
        ICollection<LugarCandidatoDto> candidatos,
        Viaje viaje)
    {
        var paradasPorId = itinerario.Paradas.ToDictionary(parada => parada.Id);
        var propuestos = CalcularReemplazos(
            tipo,
            itinerario,
            lugaresActuales,
            candidatos,
            viaje);

        foreach (var propuesto in propuestos)
        {
            if (!paradasPorId.TryGetValue(propuesto.ParadaId, out var parada))
            {
                continue;
            }

            candidatos.Remove(propuesto.Nuevo);
            candidatos.Add(propuesto.Actual);

            AplicarReemplazo(parada, propuesto.Nuevo, propuesto.Referencia);
        }

        return propuestos.Count > 0;
    }

    public IReadOnlyList<CambioRefinamientoDto> Proponer(
        TipoRefinamiento tipo,
        ItinerarioEntity itinerario,
        IReadOnlyDictionary<Guid, LugarCandidatoDto> lugaresActuales,
        IReadOnlyCollection<LugarCandidatoDto> candidatos,
        Viaje viaje)
        => CalcularReemplazos(
                tipo,
                itinerario,
                lugaresActuales,
                candidatos,
                viaje)
            .Select(propuesto => new CambioRefinamientoDto
            {
                ParadaId = propuesto.ParadaId,
                LugarActualId = propuesto.Actual.Id,
                LugarActualNombre = propuesto.Actual.Nombre,
                LugarNuevoId = propuesto.Nuevo.Id,
                LugarNuevoNombre = propuesto.Nuevo.Nombre,
                NivelPrecioActual = MapearNivelPrecio(propuesto.Actual.NivelPrecio),
                NivelPrecioNuevo = MapearNivelPrecio(propuesto.Nuevo.NivelPrecio),
                DistanciaActualMetros = propuesto.Referencia is null
                    ? null
                    : (int)Math.Round(
                        Distancia(propuesto.Actual, propuesto.Referencia.Value)),
                DistanciaNuevaMetros = propuesto.Referencia is null
                    ? null
                    : (int)Math.Round(
                        Distancia(propuesto.Nuevo, propuesto.Referencia.Value))
            })
            .ToList();

    private IReadOnlyList<ReemplazoPropuesto> CalcularReemplazos(
        TipoRefinamiento tipo,
        ItinerarioEntity itinerario,
        IReadOnlyDictionary<Guid, LugarCandidatoDto> lugaresActuales,
        IEnumerable<LugarCandidatoDto> candidatos,
        Viaje viaje)
    {
        var propuestos = new List<ReemplazoPropuesto>();
        var paradas = itinerario.Paradas
            .OrderBy(p => p.Turno)
            .ThenBy(p => p.OrdenParada)
            .Select(ClonarParada)
            .ToList();
        var pool = candidatos.ToList();

        foreach (var parada in paradas)
        {
            if (!lugaresActuales.TryGetValue(parada.LugarId, out var actual))
            {
                continue;
            }

            var referencia = ReferenciaPara(parada, paradas, itinerario, viaje, lugaresActuales);
            var compatibles = pool
                .Where(candidato => ReglasTurno.EsCompatible(parada.Turno, candidato))
                .ToList();
            ICollection<LugarCandidatoDto> candidatosTurno = compatibles.Count > 0
                ? compatibles
                : pool;

            var reemplazo = tipo switch
            {
                TipoRefinamiento.MasEconomico => ElegirMasEconomico(actual, candidatosTurno),
                TipoRefinamiento.ReducirCaminata => ElegirMasCercano(actual, candidatosTurno, referencia),
                TipoRefinamiento.MasAireLibre => ElegirAireLibre(actual, candidatosTurno, referencia),
                _ => null
            };

            if (reemplazo is null)
            {
                continue;
            }

            propuestos.Add(new ReemplazoPropuesto(
                parada.Id,
                actual,
                reemplazo,
                referencia));

            pool.Remove(reemplazo);
            pool.Add(actual);
            parada.LugarId = reemplazo.Id;
        }

        return propuestos;
    }

    private static ParadaItinerario ClonarParada(ParadaItinerario parada) => new()
    {
        Id = parada.Id,
        ItinerarioId = parada.ItinerarioId,
        LugarId = parada.LugarId,
        Turno = parada.Turno,
        OrdenParada = parada.OrdenParada,
        HoraInicio = parada.HoraInicio,
        DuracionMinutos = parada.DuracionMinutos,
        DistanciaMetrosDesdeAnterior = parada.DistanciaMetrosDesdeAnterior,
        CuadrasDesdeAnterior = parada.CuadrasDesdeAnterior,
        MinutosAPieDesdeAnterior = parada.MinutosAPieDesdeAnterior,
        OrigenParada = parada.OrigenParada,
        SugerenciaIa = parada.SugerenciaIa,
        NotasPersonales = parada.NotasPersonales,
        FechaCreacion = parada.FechaCreacion
    };

    private static short MapearNivelPrecio(NivelPresupuesto nivel) => nivel switch
    {
        NivelPresupuesto.Economico => 1,
        NivelPresupuesto.Equilibrado => 2,
        _ => 3
    };

    public IReadOnlyCollection<ParadaItinerario> SugerirTurnosLibres(
        ItinerarioEntity itinerario,
        ICollection<LugarCandidatoDto> candidatos,
        Viaje viaje)
    {
        var turnosEsperados = TurnosSegunAlcance(viaje.AlcanceTemporal);
        var turnosOcupados = new HashSet<Turno>(itinerario.Paradas.Select(p => p.Turno));
        var sugerencias = new List<ParadaItinerario>();

        foreach (var turno in turnosEsperados)
        {
            if (turnosOcupados.Contains(turno))
            {
                continue;
            }

            var compatibles = candidatos
                .Where(c => ReglasTurno.EsCompatible(turno, c)
                    && DentroDePresupuesto(c.NivelPrecio, viaje.NivelPresupuesto))
                .ToList();
            var pool = compatibles.Count > 0
                ? compatibles
                : candidatos
                    .Where(c => DentroDePresupuesto(c.NivelPrecio, viaje.NivelPresupuesto))
                    .ToList();

            var candidato = pool
                .OrderBy(c => c.NivelPrecio)
                .ThenBy(c => c.Id)
                .FirstOrDefault();

            if (candidato is null)
            {
                continue;
            }

            candidatos.Remove(candidato);
            sugerencias.Add(CrearSugerencia(itinerario, turno, candidato));
        }

        return sugerencias;
    }

    private LugarCandidatoDto? ElegirMasEconomico(
        LugarCandidatoDto actual,
        ICollection<LugarCandidatoDto> candidatos)
        => candidatos
            .Where(c => c.NivelPrecio < actual.NivelPrecio)
            .OrderBy(c => c.NivelPrecio)
            .ThenBy(c => c.Id)
            .FirstOrDefault();

    private LugarCandidatoDto? ElegirMasCercano(
        LugarCandidatoDto actual,
        ICollection<LugarCandidatoDto> candidatos,
        (double lat, double lon)? referencia)
    {
        if (referencia is null)
        {
            return null;
        }

        var distanciaActual = Distancia(actual, referencia.Value);

        return candidatos
            .Select(c => new { Candidato = c, Distancia = Distancia(c, referencia.Value) })
            .Where(x => x.Distancia < distanciaActual)
            .OrderBy(x => x.Distancia)
            .ThenBy(x => x.Candidato.Id)
            .Select(x => x.Candidato)
            .FirstOrDefault();
    }

    private LugarCandidatoDto? ElegirAireLibre(
        LugarCandidatoDto actual,
        ICollection<LugarCandidatoDto> candidatos,
        (double lat, double lon)? referencia)
    {
        if (actual.EsAireLibre)
        {
            return null;
        }

        var aireLibre = candidatos
            .Where(c => c.EsAireLibre)
            .ToList();

        if (aireLibre.Count == 0)
        {
            return null;
        }

        if (referencia is null)
        {
            return aireLibre.OrderBy(c => c.Id).First();
        }

        return aireLibre
            .Select(c => new { Candidato = c, Distancia = Distancia(c, referencia.Value) })
            .OrderBy(x => x.Distancia)
            .ThenBy(x => x.Candidato.Id)
            .Select(x => x.Candidato)
            .FirstOrDefault();
    }

    private void AplicarReemplazo(
        ParadaItinerario parada,
        LugarCandidatoDto reemplazo,
        (double lat, double lon)? referencia)
    {
        parada.LugarId = reemplazo.Id;
        parada.DuracionMinutos = reemplazo.DuracionSugeridaMinutos;
        parada.OrigenParada = OrigenParada.Refinamiento;

        if (referencia is not null)
        {
            var metros = Distancia(reemplazo, referencia.Value);
            parada.DistanciaMetrosDesdeAnterior = (int)Math.Round(metros);
            parada.CuadrasDesdeAnterior = (short)_geo.Cuadras(metros);
            parada.MinutosAPieDesdeAnterior = (short)_geo.MinutosAPie(metros);
        }

        // v1: no recalcula HoraInicio.
    }

    private static ParadaItinerario CrearSugerencia(ItinerarioEntity itinerario, Turno turno, LugarCandidatoDto candidato)
        => new()
        {
            Id = Guid.NewGuid(),
            ItinerarioId = itinerario.Id,
            LugarId = candidato.Id,
            Turno = turno,
            OrdenParada = 1,
            DuracionMinutos = candidato.DuracionSugeridaMinutos,
            OrigenParada = OrigenParada.SugerenciaHueco,
            FechaCreacion = DateTimeOffset.UtcNow
        };

    private (double lat, double lon)? ReferenciaPara(
        ParadaItinerario parada,
        IList<ParadaItinerario> paradasOrdenadas,
        ItinerarioEntity itinerario,
        Viaje viaje,
        IReadOnlyDictionary<Guid, LugarCandidatoDto> lugaresActuales)
    {
        var indice = paradasOrdenadas.IndexOf(parada);
        if (indice > 0)
        {
            var anterior = paradasOrdenadas[indice - 1];
            if (lugaresActuales.TryGetValue(anterior.LugarId, out var lugarAnterior))
            {
                return ((double)lugarAnterior.Latitud, (double)lugarAnterior.Longitud);
            }
        }

        return Origen(itinerario, viaje);
    }

    private static (double lat, double lon)? Origen(ItinerarioEntity itinerario, Viaje viaje)
    {
        if (itinerario.OrigenLatitud.HasValue && itinerario.OrigenLongitud.HasValue)
        {
            return ((double)itinerario.OrigenLatitud.Value, (double)itinerario.OrigenLongitud.Value);
        }

        if (viaje.LatitudPartida.HasValue && viaje.LongitudPartida.HasValue)
        {
            return ((double)viaje.LatitudPartida.Value, (double)viaje.LongitudPartida.Value);
        }

        return null;
    }

    private double Distancia(LugarCandidatoDto lugar, (double lat, double lon) referencia)
        => _geo.DistanciaMetros((double)lugar.Latitud, (double)lugar.Longitud, referencia.lat, referencia.lon);

    private static bool DentroDePresupuesto(NivelPresupuesto candidato, NivelPresupuesto tope)
        => candidato <= tope;

    private static IReadOnlyList<Turno> TurnosSegunAlcance(AlcanceTemporal alcance) => alcance switch
    {
        AlcanceTemporal.DiaCompleto => new[]
        {
            Turno.Manana,
            Turno.Mediodia,
            Turno.Tarde,
            Turno.Noche
        },
        AlcanceTemporal.TardeNoche => new[] { Turno.Tarde, Turno.Noche },
        AlcanceTemporal.MananaAlmuerzo => new[] { Turno.Manana, Turno.Mediodia },
        _ => new[] { Turno.Tarde }
    };

    private sealed record ReemplazoPropuesto(
        Guid ParadaId,
        LugarCandidatoDto Actual,
        LugarCandidatoDto Nuevo,
        (double lat, double lon)? Referencia);
}
