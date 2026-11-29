using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Itinerario.Application.Configuration;
using Itinerario.Application.DTOs;
using Itinerario.Application.Llm;
using Itinerario.Domain.Exceptions;
using Itinerario.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Itinerario.UnitTests.Infrastructure;

public class AnthropicClientTests
{
    [Fact]
    public async Task ChatJsonAsync_EnviaRequestCorrectoYParseaTexto()
    {
        var respuesta = RespuestaTexto(
            "{\"accion\":\"Refinar\",\"tipoRefinamiento\":\"MasCerca\"}");
        var handler = new CapturingHandler(_ => RespuestaOk(respuesta));
        var cliente = CrearCliente(handler);

        var resultado = await cliente.ChatJsonAsync<IntencionLlmCruda>(
            "prompt de prueba",
            jsonSchema: LlmSchemas.Intencion);

        Assert.NotNull(resultado);
        Assert.Equal("Refinar", resultado!.Accion);
        Assert.Equal("MasCerca", resultado.TipoRefinamiento);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/v1/messages", handler.Uri!.AbsolutePath);
        Assert.Equal("test-key", handler.ApiKey);
        Assert.Equal("2026-10-21", handler.AnthropicVersion);

        var body = JsonNode.Parse(handler.Body!)!;
        Assert.Equal("claude-haiku-5-5", body["model"]!.GetValue<string>());
        Assert.Equal(512, body["max_tokens"]!.GetValue<int>());
        Assert.Equal("user", body["messages"]![0]!["role"]!.GetValue<string>());
        Assert.Equal(
            "prompt de prueba",
            body["messages"]![0]!["content"]!.GetValue<string>());
        Assert.Equal(
            "json_schema",
            body["output_config"]!["format"]!["type"]!.GetValue<string>());
        Assert.NotNull(body["output_config"]!["format"]!["schema"]);
    }

    [Fact]
    public async Task ChatTextoAsync_NoEnviaOutputConfig()
    {
        var handler = new CapturingHandler(_ => RespuestaOk(RespuestaTexto("hola")));
        var cliente = CrearCliente(handler);

        var texto = await cliente.ChatTextoAsync("prompt de prueba");

        Assert.Equal("hola", texto);
        var body = JsonNode.Parse(handler.Body!)!;
        Assert.Null(body["output_config"]);
    }

    [Fact]
    public async Task ChatJsonAsync_LimpiaCodeFences()
    {
        var handler = new CapturingHandler(_ => RespuestaOk(
            RespuestaTexto("```json\n{\"accion\":\"Recomendar\"}\n```")));
        var cliente = CrearCliente(handler);

        var resultado = await cliente.ChatJsonAsync<IntencionLlmCruda>(
            "prompt",
            jsonSchema: LlmSchemas.Intencion);

        Assert.Equal("Recomendar", resultado.Accion);
    }

    [Fact]
    public async Task ChatJsonAsync_Refusal_LanzaServicioExternoNoDisponible()
    {
        var handler = new CapturingHandler(_ => RespuestaOk(
            RespuestaTexto("no puedo", stopReason: "refusal")));
        var cliente = CrearCliente(handler);

        await Assert.ThrowsAsync<ServicioExternoNoDisponibleException>(
            () => cliente.ChatJsonAsync<IntencionLlmCruda>(
                "prompt",
                jsonSchema: LlmSchemas.Intencion));
    }

    [Fact]
    public async Task ChatTextoAsync_RespuestaVacia_LanzaServicioExternoNoDisponible()
    {
        var handler = new CapturingHandler(_ => RespuestaOk(
            RespuestaTexto("   ")));
        var cliente = CrearCliente(handler);

        await Assert.ThrowsAsync<ServicioExternoNoDisponibleException>(
            () => cliente.ChatTextoAsync("prompt"));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ChatJsonAsync_ErrorHttp_LanzaServicioExternoNoDisponible(
        HttpStatusCode status)
    {
        var handler = new CapturingHandler(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(
                """{"error":{"message":"fallo"}}""",
                Encoding.UTF8,
                "application/json")
        });
        var cliente = CrearCliente(handler);

        await Assert.ThrowsAsync<ServicioExternoNoDisponibleException>(
            () => cliente.ChatJsonAsync<IntencionLlmCruda>(
                "prompt",
                jsonSchema: LlmSchemas.Intencion));
    }

    [Fact]
    public async Task ChatJsonAsync_SinApiKey_LanzaInvalidOperation()
    {
        var handler = new CapturingHandler(_ => RespuestaOk(
            RespuestaTexto("{\"accion\":\"Recomendar\"}")));
        var cliente = CrearCliente(handler, apiKey: "   ");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => cliente.ChatJsonAsync<IntencionLlmCruda>(
                "prompt",
                jsonSchema: LlmSchemas.Intencion));
    }

    private static AnthropicClient CrearCliente(
        CapturingHandler handler,
        string apiKey = "test-key")
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.anthropic.com")
        };

        var options = Options.Create(new LlmOptions
        {
            Provider = "Anthropic",
            Anthropic = new AnthropicOptions
            {
                BaseUrl = "https://api.anthropic.com",
                ApiKey = apiKey,
                Version = "2026-10-21",
                Model = "claude-haiku-5-5",
                MaxTokens = 512
            }
        });

        return new AnthropicClient(
            httpClient,
            options,
            NullLogger<AnthropicClient>.Instance);
    }

    private static HttpResponseMessage RespuestaOk(string json)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private static string RespuestaTexto(
        string texto,
        string stopReason = "end_turn")
        => JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["content"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["type"] = "text",
                    ["text"] = texto
                }
            },
            ["stop_reason"] = stopReason
        });

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public CapturingHandler(
            Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public HttpMethod? Method { get; private set; }

        public Uri? Uri { get; private set; }

        public string? ApiKey { get; private set; }

        public string? AnthropicVersion { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            Uri = request.RequestUri;
            ApiKey = request.Headers.TryGetValues("x-api-key", out var apiKeys)
                ? apiKeys.SingleOrDefault()
                : null;
            AnthropicVersion = request.Headers.TryGetValues(
                "anthropic-version",
                out var versions)
                ? versions.SingleOrDefault()
                : null;
            Body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return _responder(request);
        }
    }
}
