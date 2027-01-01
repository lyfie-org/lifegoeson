using Iamalive.Api.Health;
using Iamalive.Api.Hosting;
using Iamalive.Data;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("IAMALIVE_");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddIamaliveData(DataStartup.ResolveDataDirectory);
builder.Services.AddSessionCookie();
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

try
{
    app.PrepareData();
}
catch (StartupRefusedException exception)
{
    app.Logger.LogCritical("iamalive cannot start: {Reason}", exception.Message);
    return 1;
}

app.UseSecurityHeaders();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapFallback("/api/{**path}", () => Results.NotFound());

app.Run();
return 0;
