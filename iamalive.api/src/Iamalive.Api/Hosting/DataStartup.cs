using Iamalive.Data;
using Iamalive.Data.Migrations;
using Iamalive.Data.Storage;

namespace Iamalive.Api.Hosting;

public static class DataStartup
{
    public static DataDirectory ResolveDataDirectory(IServiceProvider services)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var environment = services.GetRequiredService<IHostEnvironment>();
        var root = configuration["DATA_DIR"] ?? Path.Combine(environment.ContentRootPath, "data");
        return new DataDirectory(Path.GetFullPath(root));
    }

    public static void PrepareData(this WebApplication app)
    {
        var directory = app.Services.GetRequiredService<DataDirectory>();
        RefuseUnwritable(directory);
        RefuseNetworkFileSystem(directory, FileSystemProbe.TypeOf(directory.Root), app.Configuration.GetValue<bool>("ALLOW_NETWORK_FS"));

        try
        {
            app.Services.GetRequiredService<Migrator>().Apply(Migrator.Embedded);
        }
        catch (Exception exception) when (exception is MigrationFailedException or DatabaseTooNewException)
        {
            throw new StartupRefusedException(exception.Message);
        }
    }

    public static void RefuseNetworkFileSystem(DataDirectory directory, string fileSystem, bool riskAccepted)
    {
        if (FileSystemProbe.IsNetwork(fileSystem) && !riskAccepted)
        {
            throw new StartupRefusedException(
                $"The data folder {directory.Root} is on a network filesystem ({fileSystem}), where SQLite can corrupt data. " +
                "Use a local disk or a Docker volume, or set IAMALIVE_ALLOW_NETWORK_FS=true to accept the risk.");
        }
    }

    private static void RefuseUnwritable(DataDirectory directory)
    {
        try
        {
            Directory.CreateDirectory(directory.Root);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new StartupRefusedException($"The data folder {directory.Root} cannot be created: {exception.Message}");
        }

        if (!directory.IsWritable())
        {
            throw new StartupRefusedException(
                $"The data folder {directory.Root} cannot be written to. Check its owner, that it is not read-only and that the disk is not full.");
        }
    }
}
