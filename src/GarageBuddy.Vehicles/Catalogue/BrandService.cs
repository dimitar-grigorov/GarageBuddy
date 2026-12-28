using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles;

public sealed record BrandListItem(Guid Id, string Name, DateTimeOffset CreatedAt, bool IsActive);

public sealed record BrandModelCount(string BrandName, int ModelCount);

/// <summary>The brands in the catalogue.</summary>
public sealed class BrandService(DbContext db, TimeProvider clock)
{
    private DbSet<Brand> Brands => db.Set<Brand>();

    public Task<Page<BrandListItem>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        var brands = page.Search.TrimToNull() is { } search ? Brands.Where(b => b.Name.Contains(search)) : Brands;
        return brands
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BrandListItem(b.Id, b.Name, b.CreatedAt, b.DeactivatedAt == null))
            .ToPageAsync(page, cancellationToken);
    }

    public Task<List<Option>> GetOptionsAsync(Guid? chosen = null, CancellationToken cancellationToken = default)
    {
        return Brands
            .Where(b => b.DeactivatedAt == null || b.Id == chosen)
            .OrderBy(b => b.Name)
            .Select(b => new Option(b.Id, b.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<List<BrandModelCount>> GetLargestAsync(int count, CancellationToken cancellationToken = default)
    {
        return Brands.WhereActive()
            .Select(b => new { b.Name, Count = db.Set<BrandModel>().WhereActive().Count(m => m.BrandId == b.Id) })
            .OrderByDescending(b => b.Count).ThenBy(b => b.Name)
            .Take(count)
            .Select(b => new BrandModelCount(b.Name, b.Count))
            .ToListAsync(cancellationToken);
    }

    public Task<BrandInput?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Brands
            .Where(b => b.Id == id)
            .Select(b => new BrandInput { Name = b.Name, IsDeactivated = b.DeactivatedAt != null, Version = b.Version })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(BrandInput input, CancellationToken cancellationToken = default)
    {
        var brand = new Brand();
        if (await CheckAsync(brand.Id, input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        Apply(input, brand);
        Brands.Add(brand);
        await db.SaveChangesAsync(cancellationToken);
        return brand.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, BrandInput input, CancellationToken cancellationToken = default)
    {
        if (await Brands.SingleOrDefaultAsync(b => b.Id == id, cancellationToken) is not { } brand)
        {
            return Error.NotFound("brand");
        }

        if (await CheckAsync(id, input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, brand);
        return await db.SaveIfUnchangedAsync(brand, input.Version, cancellationToken);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(Guid id, BrandInput input, CancellationToken cancellationToken)
    {
        var errors = input.Validate();
        var name = input.Name.Trim();
        return errors.Count == 0 && await Brands.AnyAsync(b => b.Name == name && b.Id != id, cancellationToken)
            ? [Error.AlreadyExists("brand", name, nameof(input.Name))]
            : errors;
    }

    private void Apply(BrandInput input, Brand brand)
    {
        brand.Name = input.Name.Trim();
        brand.SetActive(!input.IsDeactivated, clock);
    }
}
