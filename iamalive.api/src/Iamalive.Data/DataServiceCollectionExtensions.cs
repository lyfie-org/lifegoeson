using Iamalive.Data.Migrations;
using Iamalive.Data.Storage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Iamalive.Data;

public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddIamaliveData(this IServiceCollection services, Func<IServiceProvider, DataDirectory> directory)
    {
        services.AddSingleton<DataDirectory>(directory);
        services.AddSingleton<SqliteDatabase>();
        services.AddSingleton<Migrator>();

        services.AddSingleton<SqliteXmlRepository>();
        services.AddDataProtection().SetApplicationName("iamalive");
        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider =>
            new ConfigureOptions<KeyManagementOptions>(options =>
                options.XmlRepository = provider.GetRequiredService<SqliteXmlRepository>()));

        return services;
    }
}
