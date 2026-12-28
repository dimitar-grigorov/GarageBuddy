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
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Required for a new user. When a user is edited, an empty password means no change.</summary>
    [DataType(DataType.Password)]
    [StringLength(AccessLimits.MaxPasswordLength)]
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
    public async Task<List<UserListItem>> ListAsync(CancellationToken cancellationToken = default)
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
            .ToListAsync(cancellationToken);

        return [.. rows.Select(u => new UserListItem(u.Id, u.Email ?? string.Empty, u.Roles, u.IsActive))];
    }

    /// <summary>For a drop-down list. Only accounts of customers, because everyone who works here sees it.</summary>
    public Task<List<Option>> GetCustomerOptionsAsync(Guid? chosen = null, CancellationToken cancellationToken = default)
    {
        return GetActiveUsers(Roles.User).Union(db.Set<User>().Where(u => u.Id == chosen))
            .OrderBy(u => u.Email).Select(u => new Option(u.Id, u.Email!)).ToListAsync(cancellationToken);
    }

    public async Task<UserInput?> FindAsync(Guid id)
    {
        if (await users.FindByIdAsync(id.ToString()) is not { } user)
        {
            return null;
        }

        var roles = await users.GetRolesAsync(user);
        return new UserInput
        {
            Email = user.Email!,
            Roles = [.. roles.Order()],
            IsDeactivated = user.DeactivatedAt is not null,
            Version = GetVersion(user, roles),
        };
    }

    /// <summary>Also a deactivated one, because without any the setup would open again for everybody.</summary>
    public Task<bool> HasAdministratorAsync(CancellationToken cancellationToken = default) => GetUserIds(Roles.Administrator).AnyAsync(cancellationToken);

    public async Task<Result<Guid>> CreateAsync(UserInput input, CancellationToken cancellationToken = default)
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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var created = await users.CreateAsync(user, input.Password);
        if (created.Succeeded && input.Roles.Count > 0)
        {
            created = await users.AddToRolesAsync(user, input.Roles);
        }

        if (!created.Succeeded)
        {
            return Result<Guid>.Failure(created.ToResult().Errors);
        }

        await transaction.CommitAsync(cancellationToken);
        return user.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, UserInput input, CancellationToken cancellationToken = default)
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

        var roles = await users.GetRolesAsync(user);
        if (input.Version != GetVersion(user, roles))
        {
            return Error.ChangedMeanwhile();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var staysAdministrator = input.Roles.Contains(Roles.Administrator) && !input.IsDeactivated;
        if (!staysAdministrator && await IsLastAdministratorAsync(id, cancellationToken))
        {
            return new Error("last_administrator", "The last administrator cannot lose that role or be deactivated.");
        }

        var result = await UpdateAsync(user, roles, input);
        if (!result.Succeeded)
        {
            return result.ToResult();
        }

        await transaction.CommitAsync(cancellationToken);
        return Result.Success;
    }

    private async Task<IdentityResult> UpdateAsync(User user, IList<string> roles, UserInput input)
    {
        var emailChanged = !string.Equals(user.Email, input.Email, StringComparison.OrdinalIgnoreCase);
        user.Email = input.Email;
        user.UserName = input.Email;

        var wasDeactivated = user.DeactivatedAt is not null;
        var activeChanged = input.IsDeactivated != wasDeactivated;
        user.SetActive(!input.IsDeactivated, clock);

        var result = await users.UpdateAsync(user);
        if (result.Succeeded)
        {
            result = await users.RemoveFromRolesAsync(user, roles.Except(input.Roles));
        }

        if (result.Succeeded)
        {
            result = await users.AddToRolesAsync(user, input.Roles.Except(roles));
        }

        if (result.Succeeded && !string.IsNullOrEmpty(input.Password))
        {
            result = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), input.Password);
            result = result.Succeeded ? await users.UnlockAsync(user) : result;
        }
        else if (result.Succeeded && (emailChanged || activeChanged))
        {
            // It ends the open sessions of this user. For changed roles that is not needed, they are read on every request.
            result = await users.UpdateSecurityStampAsync(user);
        }

        return result;
    }

    // Two administrators who deactivate each other at the same moment would both see the other one as still there.
    // So whoever asks writes on the row of the role first, and the second one waits here until the first is done.
    private async Task<bool> IsLastAdministratorAsync(Guid id, CancellationToken cancellationToken)
    {
        await db.Set<Role>().Where(r => r.Name == Roles.Administrator)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.Name, r => r.Name), cancellationToken);

        var administrators = await GetActiveUsers(Roles.Administrator).Select(u => u.Id).ToListAsync(cancellationToken);
        return administrators.Count == 1 && administrators[0] == id;
    }

    private static IReadOnlyList<Error> Check(UserInput input)
    {
        return input.Roles.Except(Roles.All).FirstOrDefault() is { } unknown
            ? [Error.NotFound($"role {unknown}", nameof(input.Roles))]
            : input.Validate();
    }

    private IQueryable<User> GetActiveUsers(string role) => db.Set<User>().Where(u => u.DeactivatedAt == null && GetUserIds(role).Contains(u.Id));

    private IQueryable<Guid> GetUserIds(string role) =>
        db.Set<IdentityUserRole<Guid>>().Where(ur => db.Set<Role>().Any(r => r.Id == ur.RoleId && r.Name == role)).Select(ur => ur.UserId);

    // The stamp changes with the address, the password and a deactivation. It is secret, so only a hash goes out.
    private static string GetVersion(User user, IEnumerable<string> roles) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{user.SecurityStamp} {string.Join(' ', roles.Order())}")), 0, 8);
}
