using Itinerario.Application.Llm;

namespace Itinerario.UnitTests.Infrastructure;

public class LlmSchemasTests
{
    public static IEnumerable<object[]> Schemas()
    {
        yield return new object[] { LlmSchemas.Intencion };
        yield return new object[] { LlmSchemas.Mensaje };
        yield return new object[] { LlmSchemas.Bosquejo };
        yield return new object[] { LlmSchemas.Refinamiento };
    }

    [Theory]
    [MemberData(nameof(Schemas))]
    public void Schema_EsObjetoConAdditionalPropertiesFalse(System.Text.Json.Nodes.JsonNode schema)
    {
        Assert.Equal("object", schema["type"]!.GetValue<string>());
        Assert.False(schema["additionalProperties"]!.GetValue<bool>());
    }

    [Fact]
    public void Intencion_IncluyeAccionesYRefinamientos()
    {
        var json = LlmSchemas.Intencion.ToJsonString();

        Assert.Contains("Recomendar", json);
        Assert.Contains("Agregar", json);
        Assert.Contains("Reemplazar", json);
        Assert.Contains("Refinar", json);
        Assert.Contains("MasEconomico", json);
        Assert.Contains("MasCerca", json);
    }

    [Fact]
    public void Refinamiento_IncluyeLosTresTipos()
    {
        var json = LlmSchemas.Refinamiento.ToJsonString();

        Assert.Contains("MasEconomico", json);
        Assert.Contains("ReducirCaminata", json);
        Assert.Contains("MasAireLibre", json);
    }
}
