using GarageBuddy.Access;
using GarageBuddy.Settings;
using GarageBuddy.Vehicles;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Database;

/// <summary>The whole database of one garage. The modules see it only as a <see cref="DbContext"/>.</summary>
public sealed class GarageDbContext(DbContextOptions<GarageDbContext> options) : IdentityDbContext<User, Role, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(User).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Garage).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Vehicle).Assembly);

        builder.ApplyGarageConventions(Database.IsNpgsql());
    }
}
