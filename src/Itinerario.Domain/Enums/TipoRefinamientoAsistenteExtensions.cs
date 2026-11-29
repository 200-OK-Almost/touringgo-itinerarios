namespace Itinerario.Domain.Enums;

public static class TipoRefinamientoAsistenteExtensions
{
    public static TipoRefinamiento ATipoRefinamiento(this TipoRefinamientoAsistente tipo) => tipo switch
    {
        TipoRefinamientoAsistente.MasEconomico => TipoRefinamiento.MasEconomico,
        TipoRefinamientoAsistente.MasCerca => TipoRefinamiento.ReducirCaminata,
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };
}
