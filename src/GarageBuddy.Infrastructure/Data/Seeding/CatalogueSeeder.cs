using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data.Seeding;

/// <summary>Adds the brands, the models and the types to an empty catalogue. After that it belongs to the garage and is never overwritten.</summary>
public sealed class CatalogueSeeder(GarageDbContext db)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Brands.AnyAsync(cancellationToken))
        {
            return;
        }

        var data = await SeedFile.ReadAsync<CatalogueData>("catalogue.json", cancellationToken);
        foreach (var (name, models) in data.Brands)
        {
            var brand = new Brand { Name = name };
            db.Brands.Add(brand);
            db.BrandModels.AddRange(models.Select(model => new BrandModel { Brand = brand, Name = model }));
        }

        db.FuelTypes.AddRange(data.FuelTypes.Select(name => new FuelType { Name = name }));
        db.GearboxTypes.AddRange(data.GearboxTypes.Select(name => new GearboxType { Name = name }));
        db.DrivetrainTypes.AddRange(data.DrivetrainTypes.Select(name => new DrivetrainType { Name = name }));
        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed record CatalogueData(
        Dictionary<string, string[]> Brands, string[] FuelTypes, string[] GearboxTypes, string[] DrivetrainTypes);
}
