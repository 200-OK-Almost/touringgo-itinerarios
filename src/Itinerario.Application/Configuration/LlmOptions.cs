namespace Itinerario.Application.Configuration;

public class LlmOptions
{
    public const string SectionName = "Llm";

    public string Provider { get; set; } = "Ollama";

    public AnthropicOptions Anthropic { get; set; } = new();
}

public class AnthropicOptions
{
    public string BaseUrl { get; set; } = "https://api.anthropic.com";

    public string ApiKey { get; set; } = string.Empty;

    public string Version { get; set; } = "2026-10-21";

    public string Model { get; set; } = "claude-haiku-5-5";

    public int MaxTokens { get; set; } = 512;

    public double Temperature { get; set; }
}
