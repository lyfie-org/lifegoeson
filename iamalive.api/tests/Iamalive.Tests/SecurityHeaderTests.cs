using Iamalive.Tests.Support;

namespace Iamalive.Tests;

public sealed class SecurityHeaderTests : IAsyncDisposable
{
    private readonly IamaliveFactory factory = new();

    [Theory]
    [InlineData("/health")]
    [InlineData("/api/v1/missing")]
    public async Task EveryAnswerAllowsNothingFromOtherSites(string path)
    {
        var response = await factory.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("http", policy, StringComparison.Ordinal);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }

    public ValueTask DisposeAsync() => factory.DisposeAsync();
}
