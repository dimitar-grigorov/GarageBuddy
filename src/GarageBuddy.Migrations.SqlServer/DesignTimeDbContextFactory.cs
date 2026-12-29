using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Connection;
using Microsoft.EntityFrameworkCore.Design;

namespace GarageBuddy.Migrations.SqlServer;

/// <summary>For the tool "dotnet ef", while it writes a migration. It opens no database.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GarageDbContext>
{
    public GarageDbContext CreateDbContext(string[] args) => GarageDbContextFactory.Create(DatabaseProvider.SqlServer, "Server=localhost");
}
