using GarageBuddy.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Infrastructure.Data.Seeding;

/// <summary>Adds a few made-up customers, for someone who only wants to look around.</summary>
public sealed class DemoCustomersSeeder(GarageDbContext db)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Customers.AnyAsync(cancellationToken))
        {
            return;
        }

        var customers = await SeedFile.ReadAsync<List<DemoCustomer>>("demo-customers.json", cancellationToken);
        db.Customers.AddRange(customers.Select(c => new Customer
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

    private sealed record DemoCustomer(
        string Name, string? Address, string? Email, string? Phone, string? CompanyName, string? Description);
}
