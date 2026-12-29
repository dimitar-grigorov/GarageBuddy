using GarageBuddy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Identity.Services;

/// <summary>Answers the services of Application about the accounts, without showing them the accounts themselves.</summary>
internal sealed class IdentityService(GarageDbContext db) : IIdentityService
{
    public Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.Id == userId, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> GetUserEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        return await db.Users
            .Where(u => userIds.Contains(u.Id) && u.Email != null)
            .Select(u => new { u.Id, u.Email })
            .ToDictionaryAsync(u => u.Id, u => u.Email!, cancellationToken);
    }
}
