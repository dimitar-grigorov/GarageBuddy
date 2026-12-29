using GarageBuddy.Infrastructure.Data.Connection;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data;

internal static class DbContextOptionsBuilderExtensions
{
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
}
