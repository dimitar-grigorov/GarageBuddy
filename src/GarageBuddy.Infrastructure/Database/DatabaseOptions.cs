using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure;

public static class DatabaseOptions
{
    private const string Migrations = "GarageBuddy.Migrations.";

    public static DbContextOptionsBuilder UseGarageDatabase(this DbContextOptionsBuilder options, DatabaseProvider provider, string connection) =>
        provider switch
        {
            DatabaseProvider.PostgreSql => options.UseNpgsql(connection, o => o.MigrationsAssembly(Migrations + provider)),
            DatabaseProvider.SqlServer => options.UseSqlServer(connection, o => o.MigrationsAssembly(Migrations + provider)),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown database."),
        };

    /// <summary>A context outside the running application: for the tool that writes migrations and for checking a connection.</summary>
    public static GarageDbContext CreateContext(DatabaseProvider provider, string connection)
    {
        var options = new DbContextOptionsBuilder<GarageDbContext>();
        options.UseGarageDatabase(provider, connection);
        return new GarageDbContext(options.Options);
    }
}
