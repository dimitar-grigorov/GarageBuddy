using GarageBuddy.Infrastructure.Identity.Constants;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data;

internal static class GarageDbContextExtensions
{
    private static readonly TimeSpan MigrationTimeout = TimeSpan.FromHours(1);

    /// <summary>Applies the new migrations. One step over a big table may last longer than an ordinary query is allowed to.</summary>
    public static Task MigrateAsync(this GarageDbContext db, CancellationToken cancellationToken = default)
    {
        db.Database.SetCommandTimeout(MigrationTimeout);
        return db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>Tells whether the setup is over. Deactivated administrators count too, otherwise it would open again.</summary>
    public static Task<bool> HasAdministratorAsync(this GarageDbContext db, CancellationToken cancellationToken = default) =>
        db.UserRoles.AnyAsync(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Administrator), cancellationToken);
}
