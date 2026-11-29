using Itinerario.Application.DTOs;
using Itinerario.Domain.Enums;

namespace Itinerario.Application.Interfaces;

public interface IItinerarioService
{
    Task<IReadOnlyCollection<ItinerarioResponseDto>> GenerarAsync(Guid viajeId, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> CrearManualAsync(Guid viajeId, IReadOnlyCollection<Guid> lugarIds, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> ObtenerAsync(Guid viajeId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> EliminarParadaAsync(Guid viajeId, short numeroDia, Guid paradaId, string version, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> RefinarAsync(Guid viajeId, TipoRefinamiento tipo, short? numeroDia, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> RefinarPorTextoAsync(Guid viajeId, string texto, short? numeroDia, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<RefinamientoPropuestaDto> PrevisualizarRefinamientoAsync(Guid viajeId, TipoRefinamientoAsistente tipo, short? numeroDia, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> SugerirTurnosLibresAsync(Guid viajeId, short? numeroDia, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ItinerarioResponseDto>> AplicarAccionAsistenteAsync(Guid viajeId, AplicarAccionAsistenteDto dto, Guid usuarioIdSolicitante, CancellationToken cancellationToken = default);
}
