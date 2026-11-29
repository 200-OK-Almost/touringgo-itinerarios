using Itinerario.Application.DTOs;
using Itinerario.Domain.Entities;
using Itinerario.Domain.Enums;
using ItinerarioEntity = Itinerario.Domain.Entities.Itinerario;

namespace Itinerario.Application.Interfaces;

public interface IItinerarioRefiner
{
    bool Refinar(
        TipoRefinamiento tipo,
        ItinerarioEntity itinerario,
        IReadOnlyDictionary<Guid, LugarCandidatoDto> lugaresActuales,
        ICollection<LugarCandidatoDto> candidatos,
        Viaje viaje);

    IReadOnlyList<CambioRefinamientoDto> Proponer(
        TipoRefinamiento tipo,
        ItinerarioEntity itinerario,
        IReadOnlyDictionary<Guid, LugarCandidatoDto> lugaresActuales,
        IReadOnlyCollection<LugarCandidatoDto> candidatos,
        Viaje viaje);

    IReadOnlyCollection<ParadaItinerario> SugerirTurnosLibres(
        ItinerarioEntity itinerario,
        ICollection<LugarCandidatoDto> candidatos,
        Viaje viaje);
}
