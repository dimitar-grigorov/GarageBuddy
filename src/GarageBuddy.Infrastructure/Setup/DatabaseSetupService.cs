using GarageBuddy.Application;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Setup.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure.Setup;

/// <summary>Creates or migrates the database chosen in the browser, which is not in the settings yet, and leaves the rest to <see cref="GarageSetupService"/>.</summary>
public sealed class DatabaseSetupService(ILoggerFactory loggerFactory)
{
    /// <summary>True when the database already holds a garage with an administrator.</summary>
    public static async Task<bool> IsCompletedAsync(DatabaseSettings database, CancellationToken cancellationToken = default)
    {
        await using var db = GarageDbContextFactory.Create(database.Provider, database.ToConnectionString());
        return await db.HasAdministratorAsync(cancellationToken);
    }

    /// <summary>Creates or migrates the database and fills it.</summary>
    public async Task<Result> RunAsync(DatabaseSettings database, SetupInput input, CancellationToken cancellationToken = default)
    {
        await using var services = CreateServices(database);
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GarageDbContext>().MigrateAsync(cancellationToken);
        return await scope.ServiceProvider.GetRequiredService<GarageSetupService>().RunAsync(input, cancellationToken);
    }

    private ServiceProvider CreateServices(DatabaseSettings database)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.AddApplicationServices();
        builder.AddInfrastructureServices();

        // The last registration wins, so this database is used and not the one from the settings, which are empty here.
        builder.Services.AddSingleton(Options.Create(database));
        builder.Services.AddSingleton(loggerFactory);
        return builder.Services.BuildServiceProvider();
    }
}
