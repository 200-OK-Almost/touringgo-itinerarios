namespace Itinerario.Application.DTOs;

public class CambioRefinamientoDto
{
    public Guid ParadaId { get; set; }
    public Guid LugarActualId { get; set; }
    public string LugarActualNombre { get; set; } = string.Empty;
    public Guid LugarNuevoId { get; set; }
    public string LugarNuevoNombre { get; set; } = string.Empty;
    public short NivelPrecioActual { get; set; }
    public short NivelPrecioNuevo { get; set; }
    public int? DistanciaActualMetros { get; set; }
    public int? DistanciaNuevaMetros { get; set; }
}
