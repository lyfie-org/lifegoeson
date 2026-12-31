using Iamalive.Api.Health;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("IAMALIVE_");

var app = builder.Build();

app.MapHealthEndpoints();

app.Run();
