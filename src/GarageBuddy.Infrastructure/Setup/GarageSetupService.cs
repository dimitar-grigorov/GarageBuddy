using GarageBuddy.Application.Garages.Models;
using GarageBuddy.Application.Garages.Services;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Seeding;
using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;
using GarageBuddy.Infrastructure.Identity.Extensions;
using GarageBuddy.Infrastructure.Identity.Models;
using GarageBuddy.Infrastructure.Identity.Services;
using GarageBuddy.Infrastructure.Setup.Models;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Setup;

/// <summary>Fills a migrated database: the roles, the garage, the sample data and the first administrator, who comes last and marks the end.</summary>
public sealed class GarageSetupService(
    GarageDbContext db,
    GarageService garageService,
    UserService userService,
    UserManager<User> userManager,
    RolesSeeder rolesSeeder,
    CatalogueSeeder catalogueSeeder,
    DemoCustomersSeeder demoCustomersSeeder)
{
    public Task<bool> IsCompletedAsync(CancellationToken cancellationToken = default) => db.HasAdministratorAsync(cancellationToken);

    /// <summary>After an interruption it goes on from where it was and does nothing twice.</summary>
    public async Task<Result> RunAsync(SetupInput input, CancellationToken cancellationToken = default)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        if (await IsCompletedAsync(cancellationToken))
        {
            return new Error("already_set_up", "This garage already has an administrator.");
        }

        var password = await ValidatePasswordAsync(input);
        if (!password.Succeeded)
        {
            return password;
        }

        await rolesSeeder.SeedAsync();
        if (await garageService.GetForEditAsync(cancellationToken) is null)
        {
            var created = await garageService.CreateAsync(new GarageInput { Name = input.GarageName }, cancellationToken);
            if (!created.Succeeded)
            {
                return created;
            }
        }

        if (input.LoadCatalogue)
        {
            await catalogueSeeder.SeedAsync(cancellationToken);
        }

        if (input.LoadDemoCustomers)
        {
            await demoCustomersSeeder.SeedAsync(cancellationToken);
        }

        return await userService.CreateAsync(new UserInput { Email = input.Email, Password = input.Password, Roles = [Roles.Administrator] }, cancellationToken);
    }

    private async Task<Result> ValidatePasswordAsync(SetupInput input)
    {
        var user = new User { UserName = input.Email, Email = input.Email };
        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, user, input.Password);
            if (!result.Succeeded)
            {
                return result.ToResult();
            }
        }

        return Result.Success;
    }
}
