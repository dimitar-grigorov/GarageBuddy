using GarageBuddy.Infrastructure.Database;
using Microsoft.EntityFrameworkCore.Design;

namespace GarageBuddy.Migrations.PostgreSql;

/// <summary>Used only while a migration is written. No database is opened for that.</summary>
internal sealed class DesignTimeContext : IDesignTimeDbContextFactory<GarageDbContext>
{
    public GarageDbContext CreateDbContext(string[] args) =>
        GarageDatabase.CreateContext(DatabaseProvider.PostgreSql, "Host=localhost");
}
