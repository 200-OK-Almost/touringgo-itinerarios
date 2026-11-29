using System.Text.Json.Nodes;

namespace Itinerario.Application.Llm;

public static class LlmSchemas
{
    public static JsonNode Intencion { get; } = JsonNode.Parse("""
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["accion"],
      "properties": {
        "accion": {
          "type": "string",
          "enum": ["Recomendar", "Agregar", "Reemplazar", "Refinar"]
        },
        "tipoRefinamiento": {
          "anyOf": [
            { "type": "string", "enum": ["MasEconomico", "MasCerca"] },
            { "type": "null" }
          ]
        },
        "querySemantica": { "type": ["string", "null"] },
        "paradaObjetivoId": { "type": ["string", "null"] },
        "categorias": {
          "type": ["array", "null"],
          "items": { "type": "string" }
        },
        "soloAlAireLibre": { "type": ["boolean", "null"] },
        "soloBajoTecho": { "type": ["boolean", "null"] },
        "aptoNinos": { "type": ["boolean", "null"] },
        "accesibleMovilidadReducida": { "type": ["boolean", "null"] },
        "restriccionDietaria": { "type": ["string", "null"] },
        "turno": {
          "anyOf": [
            { "type": "string", "enum": ["Manana", "Mediodia", "Tarde", "Noche"] },
            { "type": "null" }
          ]
        },
        "nivelPrecioMaximo": { "type": ["integer", "null"] },
        "radioMetros": { "type": ["number", "null"] }
      }
    }
    """)!;

    public static JsonNode Mensaje { get; } = JsonNode.Parse("""
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["mensaje"],
      "properties": {
        "mensaje": { "type": "string" }
      }
    }
    """)!;

    public static JsonNode Bosquejo { get; } = JsonNode.Parse("""
    {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "titulo",
        "tipoViaje",
        "barrio",
        "alcanceTemporal",
        "nivelPresupuesto",
        "ritmoCaminata",
        "categoriaCodigos"
      ],
      "properties": {
        "titulo": { "type": "string" },
        "tipoViaje": {
          "type": "string",
          "enum": ["Solo", "Familia", "Pareja", "Amigos"]
        },
        "barrio": {
          "type": "string",
          "enum": ["Palermo", "Recoleta", "SanTelmo", "SanNicolas", "PuertoMadero"]
        },
        "alcanceTemporal": {
          "type": "string",
          "enum": ["DiaCompleto", "TardeNoche", "MananaAlmuerzo"]
        },
        "nivelPresupuesto": {
          "type": "string",
          "enum": ["Economico", "Equilibrado", "SinRestricciones"]
        },
        "ritmoCaminata": {
          "type": "string",
          "enum": ["Tranquilo", "Moderado", "Activo"]
        },
        "categoriaCodigos": {
          "type": "array",
          "items": { "type": "string" }
        }
      }
    }
    """)!;

    public static JsonNode Refinamiento { get; } = JsonNode.Parse("""
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["tipo"],
      "properties": {
        "tipo": {
          "type": "string",
          "enum": ["MasEconomico", "ReducirCaminata", "MasAireLibre"]
        }
      }
    }
    """)!;
}
