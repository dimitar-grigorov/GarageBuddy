using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Access;

public sealed record UserListItem(Guid Id, string Email, IReadOnlyList<string> Roles, bool IsActive);

public sealed class UserInput
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Required for a new user. When a user is edited, an empty password means no change.</summary>
    [DataType(DataType.Password)]
    [StringLength(128)]
    public string? Password { get; set; }

    public List<string> Roles { get; set; } = [];

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>What was read, returned unchanged, so that parallel edits are noticed.</summary>
    public string? Version { get; set; }
}

/// <summary>The accounts of the garage, managed by its administrator.</summary>
public sealed class UserService(UserManager<User> users, DbContext db, TimeProvider clock)
{
    public async Task<List<UserListItem>> ListAsync(CancellationToken cancellation = default)
    {
        var rows = await db.Set<User>()
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.Id,
                u.Email,
                IsActive = u.DeactivatedAt == null,
                Roles = db.Set<IdentityUserRole<Guid>>().Where(ur => ur.UserId == u.Id)
                    .Join(db.Set<Role>(), ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .OrderBy(name => name)
                    .ToList(),
            })
            .ToListAsync(cancellation);

        return [.. rows.Select(u => new UserListItem(u.Id, u.Email ?? string.Empty, u.Roles, u.IsActive))];
    }

    /// <summary>Accounts of customers for a drop-down list. The addresses of the people who work here are nobody else's business.</summary>
    public Task<List<Option>> CustomerOptionsAsync(Guid? chosen = null, CancellationToken cancellation = default) =>
        Active(Roles.User).Union(db.Set<User>().Where(u => u.Id == chosen))
            .OrderBy(u => u.Email).Select(u => new Option(u.Id, u.Email!)).ToListAsync(cancellation);

    public async Task<UserInput?> FindAsync(Guid id) => await users.FindByIdAsync(id.ToString()) is { } user
        ? new UserInput
        {
            Email = user.Email!,
            Roles = [.. (await users.GetRolesAsync(user)).Order()],
            IsDeactivated = user.DeactivatedAt is not null,
            Version = VersionOf(user),
        }
        : null;

    /// <summary>Also a deactivated one, because without any the setup would open again for everybody.</summary>
    public Task<bool> AnyAdministratorAsync(CancellationToken cancellation = default) => With(Roles.Administrator).AnyAsync(cancellation);

    public async Task<Result<Guid>> CreateAsync(UserInput input, CancellationToken cancellation = default)
    {
        if (Check(input) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        if (string.IsNullOrEmpty(input.Password))
        {
            return new Error("invalid", "A new user needs a password.", nameof(input.Password));
        }

        var user = new User { UserName = input.Email, Email = input.Email };
        user.SetActive(!input.IsDeactivated, clock);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var created = await users.CreateAsync(user, input.Password);
        if (created.Succeeded && input.Roles.Count > 0)
        {
            created = await users.AddToRolesAsync(user, input.Roles);
        }

        if (!created.Succeeded)
        {
            return Result<Guid>.Failure(created.ToResult().Errors);
        }

        await transaction.CommitAsync(cancellation);
        return user.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, UserInput input, CancellationToken cancellation = default)
    {
        if (Check(input) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        var user = await users.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Error.NotFound("user");
        }

        if (input.Version != VersionOf(user))
        {
            return Error.ChangedMeanwhile();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);

        var staysAdministrator = input.Roles.Contains(Roles.Administrator) && !input.IsDeactivated;
        if (!staysAdministrator && await Active(Roles.Administrator).Select(u => u.Id).ToListAsync(cancellation) is [var last] && last == id)
        {
            return new Error("last_administrator", "The last administrator cannot lose that role or be deactivated.");
        }

        var result = await UpdateAsync(user, input);
        if (!result.Succeeded)
        {
            return result.ToResult();
        }

        await transaction.CommitAsync(cancellation);
        return Result.Success;
    }

    private async Task<IdentityResult> UpdateAsync(User user, UserInput input)
    {
        var emailChanged = !string.Equals(user.Email, input.Email, StringComparison.OrdinalIgnoreCase);
        user.Email = input.Email;
        user.UserName = input.Email;

        var activeChanged = input.IsDeactivated != user.DeactivatedAt is not null;
        user.SetActive(!input.IsDeactivated, clock);

        var current = await users.GetRolesAsync(user);
        var rolesChanged = !current.ToHashSet().SetEquals(input.Roles);

        var result = await users.UpdateAsync(user);
        if (result.Succeeded && rolesChanged)
        {
            result = await users.RemoveFromRolesAsync(user, current.Except(input.Roles));
        }

        if (result.Succeeded && rolesChanged)
        {
            result = await users.AddToRolesAsync(user, input.Roles.Except(current));
        }

        if (result.Succeeded && !string.IsNullOrEmpty(input.Password))
        {
            result = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), input.Password);
            result = result.Succeeded ? await users.UnlockAsync(user) : result;
        }
        else if (result.Succeeded && (rolesChanged || emailChanged || activeChanged))
        {
            // Open sessions of this user have to sign in again and get the new rights.
            result = await users.UpdateSecurityStampAsync(user);
        }

        return result;
    }

    private static IReadOnlyList<Error> Check(UserInput input) =>
        input.Roles.Except(Roles.All).FirstOrDefault() is { } unknown
            ? [Error.NotFound($"role {unknown}", nameof(input.Roles))]
            : input.Validate();

    private IQueryable<User> Active(string role) => db.Set<User>().Where(u => u.DeactivatedAt == null && With(role).Contains(u.Id));

    private IQueryable<Guid> With(string role) =>
        db.Set<IdentityUserRole<Guid>>().Where(ur => db.Set<Role>().Any(r => r.Id == ur.RoleId && r.Name == role)).Select(ur => ur.UserId);

    // This stamp changes with the address, the password and the roles, but not with a wrong password. It is secret, so only its hash leaves the server.
    private static string VersionOf(User user) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.SecurityStamp!)), 0, 8);
}
