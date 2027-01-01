using System.Net;
using System.Net.Http.Json;
using Iamalive.Tests.Support;
using Microsoft.Data.Sqlite;

namespace Iamalive.Tests;

public sealed class HealthTests : IAsyncDisposable
{
    private readonly IamaliveFactory factory = new();

    [Fact]
    public async Task HealthReportsVersionDatabaseAndWritableDataFolder()
    {
        var (status, report) = await CheckAsync();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("ok", report.Status);
        Assert.Equal("ok", report.Database);
        Assert.True(report.DataDirectoryWritable);
        Assert.Matches(@"^\d+\.\d+\.\d+", report.Version);
    }

    [Fact]
    public async Task HealthFailsWhenTheDatabaseIsLost()
    {
        await CheckAsync();
        SqliteConnection.ClearAllPools();
        foreach (var file in Directory.GetFiles(factory.DataRoot, "iamalive.db*"))
        {
            File.Delete(file);
        }

        var (status, report) = await CheckAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal("failing", report.Status);
        Assert.Equal("failing", report.Database);
    }

    private async Task<(HttpStatusCode Status, HealthReport Report)> CheckAsync()
    {
        var response = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);
        var report = await response.Content.ReadFromJsonAsync<HealthReport>(TestContext.Current.CancellationToken);
        return (response.StatusCode, report!);
    }

    public ValueTask DisposeAsync() => factory.DisposeAsync();

    private sealed record HealthReport(string Status, string Version, string Database, bool DataDirectoryWritable, string FileSystem);
}
