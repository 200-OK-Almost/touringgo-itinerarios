using Itinerario.Domain.Enums;

namespace Itinerario.Application.DTOs;

public class RefinamientoPropuestaDto
{
    public TipoRefinamientoAsistente Tipo { get; set; }
    public short NumeroDia { get; set; }
    public string Version { get; set; } = string.Empty;
    public IReadOnlyCollection<CambioRefinamientoDto> Cambios { get; set; } =
        new List<CambioRefinamientoDto>();
}
