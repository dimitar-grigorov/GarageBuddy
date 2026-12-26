using GarageBuddy.Access;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GarageBuddy.Infrastructure;

public static class DatabaseOptions
{
    // The account tables read their version from here when there is no running application.
    private static readonly IServiceProvider Services =
        new ServiceCollection().Configure<IdentityOptions>(AccessModule.ConfigureStore).BuildServiceProvider();

    private const string Migrations = "GarageBuddy.Migrations.";

    public static DbContextOptionsBuilder UseGarageDatabase(this DbContextOptionsBuilder options, DatabaseProvider provider, string connection) =>
        provider switch
        {
            DatabaseProvider.PostgreSql => options
                .UseNpgsql(connection, o => o.MigrationsAssembly(Migrations + provider))
                .UseSnakeCaseNamingConvention(),
            DatabaseProvider.SqlServer => options
                .UseSqlServer(connection, o => o.MigrationsAssembly(Migrations + provider)),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown database."),
        };

    /// <summary>A context outside the running application: for the tool that writes migrations and for checking a connection.</summary>
    public static GarageDbContext CreateContext(DatabaseProvider provider, string connection)
    {
        var options = new DbContextOptionsBuilder<GarageDbContext>();
        options.UseGarageDatabase(provider, connection).UseApplicationServiceProvider(Services);
        return new GarageDbContext(options.Options);
    }
}
