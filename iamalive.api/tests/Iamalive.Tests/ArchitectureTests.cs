namespace Iamalive.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void TheApiLeavesSqliteToTheDataProject()
    {
        var references = typeof(Program).Assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToList();

        Assert.DoesNotContain("Microsoft.Data.Sqlite", references);
        Assert.DoesNotContain("Dapper", references);
    }
}
