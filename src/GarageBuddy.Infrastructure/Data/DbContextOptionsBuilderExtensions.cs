using GarageBuddy.Infrastructure.Data.Connection;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data;

internal static class DbContextOptionsBuilderExtensions
{
    // About five seconds, enough for a server that restarts. With the usual six a person waits for a minute.
    private const int MaxRetryCount = 3;

    /// <summary>One of the two kinds of servers, each with the project that holds its migrations.</summary>
    public static DbContextOptionsBuilder UseDatabase(this DbContextOptionsBuilder options, DatabaseProvider provider, string connectionString)
    {
        var migrations = $"GarageBuddy.Migrations.{provider}";
        return provider switch
        {
            DatabaseProvider.PostgreSql => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(migrations)).UseSnakeCaseNamingConvention(),
            DatabaseProvider.SqlServer => options.UseSqlServer(connectionString, sqlServer => sqlServer.MigrationsAssembly(migrations)),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown kind of database."),
        };
    }

    /// <summary>For the running site: what a lost connection has interrupted is repeated, and the person sees no error.</summary>
    public static DbContextOptionsBuilder EnableRetryOnFailure(this DbContextOptionsBuilder options, DatabaseProvider provider)
    {
        return provider switch
        {
            DatabaseProvider.PostgreSql => options.UseNpgsql(npgsql => npgsql.EnableRetryOnFailure(MaxRetryCount)),
            DatabaseProvider.SqlServer => options.UseSqlServer(sqlServer => sqlServer.EnableRetryOnFailure(MaxRetryCount)),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown kind of database."),
        };
    }
}
