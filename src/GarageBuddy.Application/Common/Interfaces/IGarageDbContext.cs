using GarageBuddy.Domain.Customers;
using GarageBuddy.Domain.Garages;
using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Common.Interfaces;

/// <summary>The database as the services see it: the entities and saving. The accounts are not here.</summary>
public interface IGarageDbContext
{
    DbSet<Garage> Garages { get; }

    DbSet<Customer> Customers { get; }

    DbSet<Vehicle> Vehicles { get; }

    DbSet<Brand> Brands { get; }

    DbSet<BrandModel> BrandModels { get; }

    DbSet<FuelType> FuelTypes { get; }

    DbSet<GearboxType> GearboxTypes { get; }

    DbSet<DrivetrainType> DrivetrainTypes { get; }

    /// <summary>For a service that works with more than one kind of entity.</summary>
    DbSet<TEntity> Set<TEntity>()
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves an entity that was edited, and answers with an error when someone else has changed it in the meantime.</summary>
    Task<Result> SaveIfUnchangedAsync(Entity entity, int readVersion, CancellationToken cancellationToken = default);
}
