using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Itinerario.Application.Interfaces;
using Itinerario.Infrastructure.Clients;
using Itinerario.Infrastructure.Data;
using Itinerario.Infrastructure.Repositories;
using Itinerario.Infrastructure.Telemetry;

namespace Itinerario.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IViajeRepository, ViajeRepository>();
        services.AddScoped<IItinerarioRepository, ItinerarioRepository>();
        services.AddScoped<IAsistenteTelemetry, AsistenteTelemetry>();
        services.AddScoped<IGastosRepository, GastosRepository>();

        services.AddHttpClient<ILugaresClient, LugaresClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Lugares:BaseUrl"]
                ?? throw new InvalidOperationException("Lugares:BaseUrl is not configured."));
        }).AddStandardResilienceHandler();

        var llmProvider = configuration["Llm:Provider"] ?? "Ollama";

        if (llmProvider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase))
        {
            var anthropicBaseUrl = configuration["Llm:Anthropic:BaseUrl"];

            services.AddHttpClient<ILlmClient, AnthropicClient>(client =>
            {
                client.BaseAddress = new Uri(
                    string.IsNullOrWhiteSpace(anthropicBaseUrl)
                        ? "https://api.anthropic.com"
                        : anthropicBaseUrl);
            }).AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(45);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(90);
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(90);
                options.Retry.MaxRetryAttempts = 1;
            });
        }
        else
        {
            services.AddHttpClient<ILlmClient, OllamaClient>(client =>
            {
                client.BaseAddress = new Uri(configuration["Ollama:BaseUrl"]
                    ?? throw new InvalidOperationException("Ollama:BaseUrl is not configured."));
            }).AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(120);
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
                options.Retry.MaxRetryAttempts = 1;
            });
        }

        services.AddHttpClient<IUsuariosClient, UsuariosClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Usuarios:BaseUrl"]
                ?? throw new InvalidOperationException("Usuarios:BaseUrl is not configured."));
        }).AddStandardResilienceHandler();

        return services;
    }
}