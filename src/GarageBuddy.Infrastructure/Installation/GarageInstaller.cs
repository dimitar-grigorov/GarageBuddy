using System.ComponentModel.DataAnnotations;
using GarageBuddy.Access;
using GarageBuddy.Settings;
using GarageBuddy.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure;

/// <summary>What a new garage needs to know.</summary>
public class InstallationInput
{
    [Required]
    [StringLength(GarageInput.NameLength, MinimumLength = GarageInput.NameMinLength)]
    [Display(Name = "Garage name")]
    public string GarageName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Your e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(AccessLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Load a list of common car brands and models")]
    public bool LoadCatalogue { get; set; } = true;

    [Display(Name = "Add a few made-up customers to look around")]
    public bool LoadDemoCustomers { get; set; }
}

/// <summary>Turns an empty database into a ready garage. The administrator comes last and marks the end.</summary>
public sealed class GarageInstaller(
    GarageDbContext db, UserService users, AdministratorSetup administrator, GarageService garages, CatalogueSeed catalogue)
{
    /// <summary>Works with a database that is not in the settings of the program yet.</summary>
    public static async Task<T> UseAsync<T>(DatabaseSettings database, ILoggerFactory loggers, Func<GarageInstaller, Task<T>> work)
    {
        var services = new ServiceCollection();
        services.AddSingleton(loggers).AddLogging();
        services.AddGarageBuddy(new ConfigurationBuilder().Build());

        // The last registration wins, so this is used instead of the empty settings from the line above.
        services.AddSingleton(Options.Create(database));

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<GarageInstaller>());
    }

    public Task MigrateAsync(CancellationToken cancellationToken = default) => db.Database.MigrateAsync(cancellationToken);

    public async Task<bool> HasPendingMigrationsAsync(CancellationToken cancellationToken = default) =>
        (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any();

    public async Task<string> GetLastMigrationAsync(CancellationToken cancellationToken = default) =>
        (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).Last();

    public Task<bool> IsInstalledAsync(CancellationToken cancellationToken = default) => users.HasAdministratorAsync(cancellationToken);

    public async Task<Result> InstallAsync(InstallationInput input, CancellationToken cancellationToken = default)
    {
        if (input.Validate() is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        if (await administrator.CheckAsync(input.Email, input.Password) is { Succeeded: false } refused)
        {
            return refused;
        }

        await administrator.CreateRolesAsync();
        if (await garages.FindAsync(cancellationToken) is null
            && await garages.CreateAsync(new GarageInput { Name = input.GarageName }, cancellationToken) is { Succeeded: false } notCreated)
        {
            return notCreated;
        }

        if (input.LoadCatalogue)
        {
            await catalogue.LoadCatalogueAsync(cancellationToken);
        }

        if (input.LoadDemoCustomers)
        {
            await catalogue.LoadDemoCustomersAsync(cancellationToken);
        }

        return await administrator.CreateFirstAsync(input.Email, input.Password, cancellationToken);
    }
}
