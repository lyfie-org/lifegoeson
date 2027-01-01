using System.Net;
using Iamalive.Tests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace Iamalive.Tests;

public sealed class RoutePolicyTests : IAsyncDisposable
{
    private readonly IamaliveFactory factory = new();

    [Fact]
    public void OnlyTheseRoutesAnswerWithoutSigningIn()
    {
        string[] expected = ["GET /health"];

        var open = Routes()
            .Where(route => route.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(route => MethodsOf(route).Select(method => $"{method} {route.RoutePattern.RawText}"))
            .Order(StringComparer.Ordinal);

        Assert.Equal(expected, open);
    }

    [Fact]
    public async Task EveryOtherRouteRefusesAStranger()
    {
        var client = factory.CreateClient();
        var closed = Routes().Where(route => route.Metadata.GetMetadata<IAllowAnonymous>() is null).ToList();

        Assert.NotEmpty(closed);
        foreach (var route in closed)
        {
            foreach (var method in MethodsOf(route))
            {
                using var request = new HttpRequestMessage(new HttpMethod(method), PathTo(route));
                using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

                Assert.True(
                    response.StatusCode == HttpStatusCode.Unauthorized,
                    $"{method} {route.RoutePattern.RawText} answered {(int)response.StatusCode}");
            }
        }
    }

    private List<RouteEndpoint> Routes() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

    private static IReadOnlyList<string> MethodsOf(RouteEndpoint route) =>
        route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET", "POST", "PUT", "DELETE"];

    private static string PathTo(RouteEndpoint route) =>
        "/" + string.Join('/', route.RoutePattern.PathSegments.Select(segment =>
            string.Concat(segment.Parts.Select(part => part is RoutePatternLiteralPart literal
                ? literal.Content
                : Guid.Empty.ToString()))));

    public ValueTask DisposeAsync() => factory.DisposeAsync();
}
