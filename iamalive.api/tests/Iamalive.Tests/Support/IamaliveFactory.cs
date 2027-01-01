using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Iamalive.Tests.Support;

public sealed class IamaliveFactory : WebApplicationFactory<Program>
{
    public string DataRoot { get; } = ScratchFolder.Create();

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("DATA_DIR", DataRoot);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        Directory.Delete(DataRoot, recursive: true);
    }
}
