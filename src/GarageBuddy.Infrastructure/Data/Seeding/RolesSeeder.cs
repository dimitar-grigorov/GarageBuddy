using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Data.Seeding;

/// <summary>Adds the roles that are not in the database yet.</summary>
public sealed class RolesSeeder(RoleManager<Role> roleManager)
{
    public async Task SeedAsync()
    {
        foreach (var name in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(name))
            {
                var result = await roleManager.CreateAsync(new Role(name));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"The role {name} was not created: {result}");
                }
            }
        }
    }
}
