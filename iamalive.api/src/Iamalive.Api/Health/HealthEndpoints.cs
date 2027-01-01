using Iamalive.Api.Hosting;
using Iamalive.Data;
using Iamalive.Data.Storage;

namespace Iamalive.Api.Health;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", Check).AllowAnonymous();
    }

    private static async Task<IResult> Check(SqliteDatabase database, DataDirectory directory, CancellationToken cancellationToken)
    {
        var databaseOk = await database.AnswersAsync(cancellationToken);
        var writable = directory.IsWritable();
        var healthy = databaseOk && writable;
        var report = new HealthReport(
            healthy ? "ok" : "failing",
            AppVersion.Current,
            databaseOk ? "ok" : "failing",
            writable,
            FileSystemProbe.TypeOf(directory.Root));

        return Results.Json(report, statusCode: healthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    }

    private sealed record HealthReport(string Status, string Version, string Database, bool DataDirectoryWritable, string FileSystem);
}
