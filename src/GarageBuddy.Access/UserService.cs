using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Access;

public sealed record UserListItem(Guid Id, string Email, IReadOnlyList<string> Roles);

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
}

/// <summary>The accounts of the garage, managed by its administrator.</summary>
public sealed class UserService(UserManager<User> users, DbContext db)
{
    public async Task<List<UserListItem>> ListAsync(CancellationToken cancellation = default)
    {
        var rows = await db.Set<User>()
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.Id,
                u.Email,
                Roles = db.Set<IdentityUserRole<Guid>>().Where(ur => ur.UserId == u.Id)
                    .Join(db.Set<Role>(), ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .OrderBy(name => name)
                    .ToList(),
            })
            .ToListAsync(cancellation);

        return [.. rows.Select(u => new UserListItem(u.Id, u.Email ?? string.Empty, u.Roles))];
    }

    public Task<List<Option>> OptionsAsync(CancellationToken cancellation = default) =>
        db.Set<User>().OrderBy(u => u.Email).Select(u => new Option(u.Id, u.Email!)).ToListAsync(cancellation);

    public async Task<UserInput?> FindAsync(Guid id, CancellationToken cancellation = default) =>
        (await ListAsync(cancellation)).SingleOrDefault(u => u.Id == id) is { } user
            ? new UserInput { Email = user.Email, Roles = [.. user.Roles] }
            : null;

    public Task<bool> AnyAdministratorAsync(CancellationToken cancellation = default) =>
        Administrators().AnyAsync(cancellation);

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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);

        if (!input.Roles.Contains(Roles.Administrator) && !await Administrators().AnyAsync(u => u.Id != id, cancellation))
        {
            return new Error("last_administrator", "The last administrator cannot lose that role.", nameof(input.Roles));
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
        }
        else if (result.Succeeded && (rolesChanged || emailChanged))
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

    private IQueryable<User> Administrators() =>
        db.Set<User>().Where(u => db.Set<IdentityUserRole<Guid>>()
            .Any(ur => ur.UserId == u.Id && db.Set<Role>().Any(r => r.Id == ur.RoleId && r.Name == Roles.Administrator)));
}
