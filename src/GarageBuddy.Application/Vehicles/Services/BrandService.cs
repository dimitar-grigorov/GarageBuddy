using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Vehicles.Services;

/// <summary>The brands to choose from for a vehicle. No two have the same name.</summary>
public sealed class BrandService(IGarageDbContext db, TimeProvider clock)
{
    public Task<PagedList<BrandListItem>> ListAsync(PageRequest request, CancellationToken cancellationToken = default)
    {
        IQueryable<Brand> brands = db.Brands;
        if (request.Search is not null)
        {
            brands = brands.Where(b => b.Name.Contains(request.Search));
        }

        return brands
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BrandListItem(b.Id, b.Name, b.CreatedAt, b.DeactivatedAt == null))
            .ToPagedListAsync(request, cancellationToken);
    }

    public Task<List<SelectOption>> GetOptionsAsync(Guid? selectedId = null, CancellationToken cancellationToken = default) =>
        db.Brands.ToOptionsAsync(selectedId, cancellationToken);

    /// <summary>The brands with the most models, for the chart on the public page.</summary>
    public Task<List<BrandWithModelCount>> GetTopByModelCountAsync(int count, CancellationToken cancellationToken = default)
    {
        var models = db.BrandModels.WhereActive();
        return db.Brands
            .WhereActive()
            .Select(b => new { b.Name, ModelCount = models.Count(m => m.BrandId == b.Id) })
            .OrderByDescending(b => b.ModelCount).ThenBy(b => b.Name)
            .Take(count)
            .Select(b => new BrandWithModelCount(b.Name, b.ModelCount))
            .ToListAsync(cancellationToken);
    }

    public Task<BrandInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Brands
            .Where(b => b.Id == id)
            .Select(b => new BrandInput { Name = b.Name, IsDeactivated = b.DeactivatedAt != null, Version = b.Version })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(BrandInput input, CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(input, existingId: null, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        var brand = new Brand { Name = input.Name };
        brand.SetActive(!input.IsDeactivated, clock);
        db.Brands.Add(brand);
        await db.SaveChangesAsync(cancellationToken);
        return brand.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, BrandInput input, CancellationToken cancellationToken = default)
    {
        var brand = await db.Brands.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (brand is null)
        {
            return Error.NotFound("brand");
        }

        var errors = await ValidateAsync(input, id, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        brand.Name = input.Name;
        brand.SetActive(!input.IsDeactivated, clock);
        return await db.SaveIfUnchangedAsync(brand, input.Version, cancellationToken);
    }

    private async Task<List<Error>> ValidateAsync(BrandInput input, Guid? existingId, CancellationToken cancellationToken)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count == 0 && await db.Brands.AnyAsync(b => b.Name == input.Name && b.Id != existingId, cancellationToken))
        {
            errors.Add(Error.AlreadyExists("brand", input.Name, nameof(input.Name)));
        }

        return errors;
    }
}
