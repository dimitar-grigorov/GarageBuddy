using System.Text.Json;
using GarageBuddy.Vehicles.Customers;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles.Catalogue;

/// <summary>Fills an empty catalogue once. After that it belongs to the garage and is never overwritten.</summary>
public sealed class CatalogueSeed(DbContext db)
{
    public async Task LoadCatalogueAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Set<Brand>().AnyAsync(cancellationToken))
        {
            return;
        }

        var data = await ReadAsync<CatalogueData>("catalogue.json", cancellationToken);
        foreach (var (name, models) in data.Brands)
        {
            var brand = new Brand { Name = name };
            db.Add(brand);
            db.AddRange(models.Select(model => new BrandModel { Brand = brand, Name = model }));
        }

        db.AddRange(data.FuelTypes.Select(name => new FuelType { Name = name }));
        db.AddRange(data.GearboxTypes.Select(name => new GearboxType { Name = name }));
        db.AddRange(data.DriveTypes.Select(name => new DriveType { Name = name }));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A few made-up customers, only for someone who wants to look around.</summary>
    public async Task LoadDemoCustomersAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Set<Customer>().AnyAsync(cancellationToken))
        {
            return;
        }

        var customers = await ReadAsync<List<DemoCustomer>>("demo-customers.json", cancellationToken);
        db.AddRange(customers.Select(c => new Customer
        {
            Name = c.Name,
            Address = c.Address,
            Email = c.Email,
            Phone = c.Phone,
            CompanyName = c.CompanyName,
            Description = c.Description,
        }));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(string file, CancellationToken cancellationToken)
    {
        var assembly = typeof(CatalogueSeed).Assembly;
        await using var stream = assembly.GetManifestResourceStream($"{assembly.GetName().Name}.Data.{file}")
            ?? throw new InvalidOperationException($"The data file {file} is missing from the program.");
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"The data file {file} is empty.");
    }

    private sealed record CatalogueData(
        Dictionary<string, string[]> Brands, string[] FuelTypes, string[] GearboxTypes, string[] DriveTypes);

    private sealed record DemoCustomer(
        string Name, string? Address, string? Email, string? Phone, string? CompanyName, string? Description);
}
