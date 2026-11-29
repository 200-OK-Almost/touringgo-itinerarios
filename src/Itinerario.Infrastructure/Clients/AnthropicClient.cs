using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Itinerario.Application.Configuration;
using Itinerario.Application.Interfaces;
using Itinerario.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.Timeout;

namespace Itinerario.Infrastructure.Clients;

public class AnthropicClient : ILlmClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly AnthropicOptions _options;
    private readonly ILogger<AnthropicClient> _logger;

    public AnthropicClient(
        HttpClient httpClient,
        IOptions<LlmOptions> options,
        ILogger<AnthropicClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value.Anthropic;
        _logger = logger;
    }

    public async Task<T> ChatJsonAsync<T>(
        string prompt,
        CancellationToken cancellationToken = default,
        JsonNode? jsonSchema = null)
    {
        var contenido = await CompletarAsync(prompt, jsonSchema, cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<T>(ExtraerJson(contenido), JsonOptions)
                ?? throw new InvalidOperationException(
                    "El proveedor LLM devolvió una respuesta JSON vacía.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "El proveedor LLM devolvió un JSON inválido.",
                ex);
        }
    }

    public Task<string> ChatTextoAsync(
        string prompt,
        CancellationToken cancellationToken = default)
        => CompletarAsync(prompt, jsonSchema: null, cancellationToken);

    private async Task<string> CompletarAsync(
        string prompt,
        JsonNode? jsonSchema,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("Llm:Anthropic:ApiKey no está configurada.");
        }

        var payload = ConstruirRequest(prompt, jsonSchema);

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/messages");
        request.Headers.Add("x-api-key", _options.ApiKey.Trim());
        request.Headers.Add("anthropic-version", _options.Version);
        request.Content = new StringContent(
            payload.ToJsonString(JsonOptions),
            Encoding.UTF8,
            "application/json");

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var detalle = await LeerBodySeguroAsync(response, cancellationToken);

                _logger.LogWarning(
                    "Anthropic respondió {StatusCode}. Detalle: {Detalle}",
                    (int)response.StatusCode,
                    Truncar(detalle, 500));

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    throw new ServicioExternoNoDisponibleException(
                        "No se pudo autenticar con el proveedor LLM.");
                }

                throw new ServicioExternoNoDisponibleException(
                    "El proveedor LLM no está disponible.");
            }

            var resultado = await response.Content.ReadFromJsonAsync<AnthropicResponse>(
                JsonOptions,
                cancellationToken);

            if (string.Equals(
                    resultado?.StopReason,
                    "refusal",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "El proveedor LLM rechazó la solicitud.");
            }

            var texto = string.Concat(
                (resultado?.Content ?? new List<AnthropicContentBlock>())
                    .Where(bloque => string.Equals(
                        bloque.Type,
                        "text",
                        StringComparison.OrdinalIgnoreCase))
                    .Select(bloque => bloque.Text)
                    .Where(bloque => !string.IsNullOrWhiteSpace(bloque)));

            if (string.IsNullOrWhiteSpace(texto))
            {
                throw new InvalidOperationException(
                    "El proveedor LLM devolvió una respuesta vacía.");
            }

            return texto;
        }
        catch (HttpRequestException ex)
        {
            throw new ServicioExternoNoDisponibleException(
                "No se pudo contactar con el proveedor LLM.",
                ex);
        }
        catch (TimeoutRejectedException)
        {
            throw new ServicioExternoNoDisponibleException(
                "El proveedor LLM no respondió a tiempo.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ServicioExternoNoDisponibleException(
                "El proveedor LLM no respondió a tiempo.");
        }
    }

    private JsonObject ConstruirRequest(string prompt, JsonNode? jsonSchema)
    {
        var payload = new JsonObject
        {
            ["model"] = _options.Model,
            ["max_tokens"] = _options.MaxTokens,
            ["temperature"] = _options.Temperature,
            ["messages"] = new JsonArray(
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = prompt
                })
        };

        if (jsonSchema is not null)
        {
            payload["output_config"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["schema"] = jsonSchema.DeepClone()
                }
            };
        }

        return payload;
    }

    private static string ExtraerJson(string contenido)
    {
        var limpio = contenido.Trim();

        if (limpio.StartsWith("```", StringComparison.Ordinal))
        {
            var inicio = limpio.IndexOf('\n');

            if (inicio >= 0)
            {
                limpio = limpio[(inicio + 1)..];
            }

            var fin = limpio.LastIndexOf("```", StringComparison.Ordinal);

            if (fin >= 0)
            {
                limpio = limpio[..fin];
            }

            limpio = limpio.Trim();
        }

        var primerLlave = limpio.IndexOf('{');
        var ultimaLlave = limpio.LastIndexOf('}');

        return primerLlave >= 0 && ultimaLlave > primerLlave
            ? limpio[primerLlave..(ultimaLlave + 1)]
            : limpio;
    }

    private static async Task<string> LeerBodySeguroAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string Truncar(string texto, int maximo)
        => texto.Length <= maximo ? texto : texto[..maximo];

    private sealed class AnthropicResponse
    {
        [JsonPropertyName("content")]
        public List<AnthropicContentBlock>? Content { get; set; }

        [JsonPropertyName("stop_reason")]
        public string? StopReason { get; set; }
    }

    private sealed class AnthropicContentBlock
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
