using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CompanyScorecard.Api.Health;

/// <summary>
/// <c>/api/health</c>: girişsiz; yanıt yalnız <c>{"api":"up","database":"up|down"}</c>.
/// Veritabanı düşükse 503 (spec 0001, Gereksinim 4 ve 6).
/// </summary>
public static class HealthResponse
{
    public const string Path = "/api/health";
    public const string DatabaseCheckName = "database";

    public static IEndpointConventionBuilder MapScorecardHealth(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapHealthChecks(Path, new HealthCheckOptions
        {
            ResponseWriter = WriteAsync,
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
            },
        }).AllowAnonymous();
    }

    private static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var databaseUp = report.Entries.TryGetValue(DatabaseCheckName, out var entry) && entry.Status == HealthStatus.Healthy;
        context.Response.ContentType = "application/json";
        context.Response.Headers.CacheControl = "no-store";
        return JsonSerializer.SerializeAsync(context.Response.Body, new HealthBody("up", databaseUp ? "up" : "down"), JsonOptions);
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record HealthBody(string Api, string Database);
}
