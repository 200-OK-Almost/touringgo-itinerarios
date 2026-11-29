using System.Text.Json.Nodes;

namespace Itinerario.Application.Interfaces;

public interface ILlmClient
{
    Task<T> ChatJsonAsync<T>(
        string prompt,
        CancellationToken cancellationToken = default,
        JsonNode? jsonSchema = null);

    Task<string> ChatTextoAsync(
        string prompt,
        CancellationToken cancellationToken = default);
}
