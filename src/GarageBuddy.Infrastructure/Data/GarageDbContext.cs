using System.Text.Json;
using GarageBuddy.Domain.Customers;
using GarageBuddy.Domain.Garages;
using GarageBuddy.Domain.Vehicles;
using GarageBuddy.Infrastructure.Data.Conventions;
using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data;

/// <summary>The whole database of one garage. The services see it as <see cref="IGarageDbContext"/>, without the accounts.</summary>
public sealed class GarageDbContext(DbContextOptions<GarageDbContext> options)
    : IdentityDbContext<User, Role, Guid>(options), IGarageDbContext
{
    private const string PostgreSqlCollation = "ci";
    private const string SqlServerCollation = "Latin1_General_100_CI_AS";

    public DbSet<Garage> Garages => Set<Garage>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<Brand> Brands => Set<Brand>();

    public DbSet<BrandModel> BrandModels => Set<BrandModel>();

    public DbSet<FuelType> FuelTypes => Set<FuelType>();

    public DbSet<GearboxType> GearboxTypes => Set<GearboxType>();

    public DbSet<DrivetrainType> DrivetrainTypes => Set<DrivetrainType>();

    public async Task<Result> SaveIfUnchangedAsync(Entity entity, int readVersion, CancellationToken cancellationToken = default)
    {
        // The version is compared with the one the person saw, not with the one read a moment ago.
        Entry(entity).Property(e => e.Version).OriginalValue = readVersion;
        try
        {
            await SaveChangesAsync(cancellationToken);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.ChangedMeanwhile();
        }
    }

    // What is the same for every table, so that no configuration has to repeat it. What a configuration says itself is stronger.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Conventions.Add(_ => new EntityConvention(Database.IsNpgsql() ? PostgreSqlCollation : SqlServerCollation));

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identity names its tables by hand, such as AspNetUserClaims, and UseSnakeCaseNamingConvention does not change such names.
        foreach (var entity in builder.Model.GetEntityTypes().Where(e => e.GetTableName()!.StartsWith("AspNet", StringComparison.Ordinal)))
        {
            var name = entity.GetTableName()!["AspNet".Length..];
            entity.SetTableName(Database.IsNpgsql() ? JsonNamingPolicy.SnakeCaseLower.ConvertName(name) : name);
        }

        if (Database.IsNpgsql())
        {
            // PostgreSQL has none ready that ignores letter case. Searching in such a column needs version 18.
            builder.HasCollation(PostgreSqlCollation, locale: "und-u-ks-level2", provider: "icu", deterministic: false);
        }

        builder.ApplyConfigurationsFromAssembly(typeof(GarageDbContext).Assembly);
    }
}
