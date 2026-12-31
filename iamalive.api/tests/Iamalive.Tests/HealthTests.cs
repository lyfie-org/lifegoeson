using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Iamalive.Tests;

public sealed class HealthTests : IAsyncDisposable
{
    private readonly WebApplicationFactory<Program> factory = new();

    [Fact]
    public async Task HealthReportsTheVersion()
    {
        var response = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);
        var report = await response.Content.ReadFromJsonAsync<HealthReport>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", report!.Status);
        Assert.Matches(@"^\d+\.\d+\.\d+", report.Version);
    }

    public ValueTask DisposeAsync() => factory.DisposeAsync();

    private sealed record HealthReport(string Status, string Version);
}
