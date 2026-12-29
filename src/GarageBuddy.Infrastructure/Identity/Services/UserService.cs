using System.Security.Cryptography;
using System.Text;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;
using GarageBuddy.Infrastructure.Identity.Extensions;
using GarageBuddy.Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Identity.Services;

/// <summary>The accounts of the garage, managed by its administrator.</summary>
public sealed class UserService(UserManager<User> userManager, GarageDbContext db, TimeProvider clock)
{
    public async Task<List<UserListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        var rows = await db.Users
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.Id,
                u.Email,
                IsActive = u.DeactivatedAt == null,
                Roles = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .OrderBy(name => name)
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(u => new UserListItem(u.Id, u.Email ?? string.Empty, u.Roles, u.IsActive))];
    }

    /// <summary>For a drop-down list. Only accounts of customers, because everyone who works here sees it.</summary>
    public Task<List<SelectOption>> GetCustomerOptionsAsync(Guid? selectedId = null, CancellationToken cancellationToken = default)
    {
        var customerIds = GetActiveUsers(Roles.Customer).Select(u => u.Id);
        return db.Users
            .Where(u => customerIds.Contains(u.Id) || u.Id == selectedId)
            .OrderBy(u => u.Email)
            .Select(u => new SelectOption(u.Id, u.Email!))
            .ToListAsync(cancellationToken);
    }

    public async Task<UserInput?> GetForEditAsync(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return new UserInput
        {
            Email = user.Email!,
            Roles = [.. roles.Order()],
            IsDeactivated = user.DeactivatedAt is not null,
            Version = GetVersion(user, roles),
        };
    }

    public Task<Result<Guid>> CreateAsync(UserInput input, CancellationToken cancellationToken = default) =>
        RunInTransactionAsync(() => CreateUserAsync(input), cancellationToken);

    public Task<Result> UpdateAsync(Guid id, UserInput input, CancellationToken cancellationToken = default) =>
        RunInTransactionAsync(() => UpdateUserAsync(id, input, cancellationToken), cancellationToken);

    // Identity saves after every step, and only all of them together are a change. After a lost connection they begin again from the first one.
    private async Task<TResult> RunInTransactionAsync<TResult>(Func<Task<TResult>> work, CancellationToken cancellationToken)
        where TResult : Result
    {
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var result = await work();
            if (result.Succeeded)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return result;
        });
    }

    private async Task<Result<Guid>> CreateUserAsync(UserInput input)
    {
        var errors = Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        if (string.IsNullOrEmpty(input.Password))
        {
            return new Error("invalid", "A new user needs a password.", nameof(input.Password));
        }

        var user = new User { UserName = input.Email, Email = input.Email };
        user.SetActive(!input.IsDeactivated, clock);

        var created = await userManager.CreateAsync(user, input.Password);
        if (created.Succeeded && input.Roles.Count > 0)
        {
            created = await userManager.AddToRolesAsync(user, input.Roles);
        }

        return created.Succeeded ? user.Id : created.ToErrors();
    }

    private async Task<Result> UpdateUserAsync(Guid id, UserInput input, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Error.NotFound("user");
        }

        var errors = Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        var roles = await userManager.GetRolesAsync(user);
        if (input.Version != GetVersion(user, roles))
        {
            return Error.ChangedMeanwhile();
        }

        var staysAdministrator = input.Roles.Contains(Roles.Administrator) && !input.IsDeactivated;
        if (!staysAdministrator && await IsLastAdministratorAsync(id, cancellationToken))
        {
            return new Error("last_administrator", "The last administrator cannot lose that role or be deactivated.");
        }

        var result = await SaveChangesToUserAsync(user, roles, input);
        return result.ToResult();
    }

    private async Task<IdentityResult> SaveChangesToUserAsync(User user, IList<string> roles, UserInput input)
    {
        var emailChanged = !string.Equals(user.Email, input.Email, StringComparison.OrdinalIgnoreCase);
        user.Email = input.Email;
        user.UserName = input.Email;

        var wasDeactivated = user.DeactivatedAt is not null;
        var activeChanged = input.IsDeactivated != wasDeactivated;
        user.SetActive(!input.IsDeactivated, clock);

        var result = await userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            result = await userManager.RemoveFromRolesAsync(user, roles.Except(input.Roles));
        }

        if (result.Succeeded)
        {
            result = await userManager.AddToRolesAsync(user, input.Roles.Except(roles));
        }

        if (result.Succeeded && !string.IsNullOrEmpty(input.Password))
        {
            result = await userManager.ResetPasswordAsync(user, await userManager.GeneratePasswordResetTokenAsync(user), input.Password);
            result = result.Succeeded ? await userManager.UnlockAsync(user) : result;
        }
        else if (result.Succeeded && (emailChanged || activeChanged))
        {
            // It ends the open sessions of this user. For changed roles that is not needed, they are read on every request.
            result = await userManager.UpdateSecurityStampAsync(user);
        }

        return result;
    }

    private async Task<bool> IsLastAdministratorAsync(Guid id, CancellationToken cancellationToken)
    {
        var administrators = await GetActiveUsers(Roles.Administrator).Select(u => u.Id).ToListAsync(cancellationToken);
        return administrators.Count == 1 && administrators[0] == id;
    }

    // Not the ConcurrencyStamp: it changes with every wrong password too, which is not an edit by somebody else.
    // The security stamp is secret, so only a hash goes out.
    private static string GetVersion(User user, IEnumerable<string> roles)
    {
        var state = $"{user.SecurityStamp} {user.Email} {string.Join(' ', roles.Order())}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(state)));
    }

    private static List<Error> Validate(UserInput input)
    {
        var unknownRole = input.Roles.Except(Roles.All).FirstOrDefault();
        return unknownRole is null
            ? InputValidator.Validate(input)
            : [Error.NotFound($"role {unknownRole}", nameof(input.Roles))];
    }

    private IQueryable<User> GetActiveUsers(string role)
    {
        var userIds = db.UserRoles.Where(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)).Select(ur => ur.UserId);
        return db.Users.Where(u => u.DeactivatedAt == null && userIds.Contains(u.Id));
    }
}
