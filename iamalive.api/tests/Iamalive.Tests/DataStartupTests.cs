using Iamalive.Api.Hosting;
using Iamalive.Data;

namespace Iamalive.Tests;

public sealed class DataStartupTests
{
    private static readonly DataDirectory Shared = new("/mnt/share/iamalive");

    [Fact]
    public void ANetworkFileSystemIsRefusedWithAWayOut()
    {
        var refusal = Assert.Throws<StartupRefusedException>(() => DataStartup.RefuseNetworkFileSystem(Shared, "nfs4", riskAccepted: false));

        Assert.Contains("nfs4", refusal.Message, StringComparison.Ordinal);
        Assert.Contains("IAMALIVE_ALLOW_NETWORK_FS=true", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("nfs4", true)]
    [InlineData("ext4", false)]
    public void ALocalDiskOrAnAcceptedRiskIsAllowed(string fileSystem, bool riskAccepted)
    {
        DataStartup.RefuseNetworkFileSystem(Shared, fileSystem, riskAccepted);
    }
}
