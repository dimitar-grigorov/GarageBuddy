using GarageBuddy.Infrastructure.Data.Connection;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data;

/// <summary>Creates a context without the running program: to write migrations and to look at a database.</summary>
public static class GarageDbContextFactory
{
    public static GarageDbContext Create(DatabaseProvider provider, string connectionString)
    {
        var options = new DbContextOptionsBuilder<GarageDbContext>();
        options.UseDatabase(provider, connectionString);
        return new GarageDbContext(options.Options);
    }
}
