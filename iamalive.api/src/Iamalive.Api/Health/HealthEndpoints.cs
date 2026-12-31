using Iamalive.Api.Hosting;

namespace Iamalive.Api.Health;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => new HealthReport("ok", AppVersion.Current));
    }

    private sealed record HealthReport(string Status, string Version);
}
