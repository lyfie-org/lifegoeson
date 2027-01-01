using Iamalive.Api.Health;
using Iamalive.Api.Hosting;
using Iamalive.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("IAMALIVE_");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddIamaliveData(DataStartup.ResolveDataDirectory);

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

app.MapHealthEndpoints();

app.Run();
return 0;
