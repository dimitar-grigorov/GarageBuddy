using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

/// <summary>Prepares an empty database: the roles and the first administrator.</summary>
public sealed class AdministratorSetup(RoleManager<Role> roles, UserManager<User> accounts, UserService users)
{
    public async Task CreateRolesAsync()
    {
        foreach (var name in Roles.All)
        {
            if (!await roles.RoleExistsAsync(name))
            {
                var result = await roles.CreateAsync(new Role(name));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"The role {name} was not created: {result}");
                }
            }
        }
    }

    /// <summary>Whether this password would be accepted, before anything is written.</summary>
    public async Task<Result> CheckAsync(string email, string password)
    {
        foreach (var rule in accounts.PasswordValidators)
        {
            var result = await rule.ValidateAsync(accounts, new User { UserName = email, Email = email }, password);
            if (!result.Succeeded)
            {
                return result.ToResult();
            }
        }

        return Result.Success;
    }

    /// <summary>Works only while there is no administrator, so nobody can take over a garage later.</summary>
    public async Task<Result<Guid>> CreateFirstAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        return await users.HasAdministratorAsync(cancellationToken)
            ? new Error("already_set_up", "This garage already has an administrator.")
            : await users.CreateAsync(new UserInput { Email = email, Password = password, Roles = [Roles.Administrator] }, cancellationToken);
    }
}
