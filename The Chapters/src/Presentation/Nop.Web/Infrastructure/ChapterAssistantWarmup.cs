using System.Net.Http.Json;

namespace Nop.Web.Infrastructure;

internal sealed class ChapterAssistantWarmup(IConfiguration configuration, IHttpClientFactory clients,
    ILogger<ChapterAssistantWarmup> logger) : BackgroundService
{
    internal const string KeepAlive = "30m";
    internal const int ContextSize = 8192;

    internal static string Model(IConfiguration configuration) =>
        configuration["ChapterAssistant:Model"] is { } model && !string.IsNullOrWhiteSpace(model)
            ? model.Trim() : "qwen3.5:9b";

    internal static Uri Endpoint(IConfiguration configuration, string operation)
    {
        var baseUrl = configuration["ChapterAssistant:BaseUrl"]?.Trim().TrimEnd('/');
        return Uri.TryCreate(baseUrl + "/api/" + operation, UriKind.Absolute, out var endpoint) &&
            endpoint.Scheme is "http" or "https"
            ? endpoint : new Uri("http://127.0.0.1:11434/api/" + operation);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var client = clients.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(65);
        try
        {
            using var response = await client.PostAsJsonAsync(Endpoint(configuration, "generate"), new
            {
                model = Model(configuration),
                stream = false,
                keep_alive = KeepAlive,
                options = new { num_ctx = ContextSize }
            }, stoppingToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException ||
            (ex is OperationCanceledException && !stoppingToken.IsCancellationRequested))
        {
            logger.LogDebug(ex, "Qatayef could not warm up its model. The next chat request can retry.");
        }
    }
}
