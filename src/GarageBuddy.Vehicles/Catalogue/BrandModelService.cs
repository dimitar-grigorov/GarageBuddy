using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles;

public sealed record BrandModelListItem(Guid Id, string Name, string BrandName, DateTimeOffset CreatedAt, bool IsActive);

/// <summary>The models of each brand. A model with vehicles stays with its brand.</summary>
public sealed class BrandModelService(DbContext db, TimeProvider clock)
{
    private DbSet<BrandModel> Models => db.Set<BrandModel>();

    public Task<Page<BrandModelListItem>> ListAsync(PageRequest page, Guid? brandId = null, CancellationToken cancellationToken = default)
    {
        IQueryable<BrandModel> models = Models;
        if (brandId is not null)
        {
            models = models.Where(m => m.BrandId == brandId);
        }

        if (page.Search.TrimToNull() is { } search)
        {
            models = models.Where(m => m.Name.Contains(search) || m.Brand.Name.Contains(search));
        }

        return models
            .OrderBy(m => m.Name).ThenBy(m => m.Brand.Name).ThenBy(m => m.Id)
            .Select(m => new BrandModelListItem(m.Id, m.Name, m.Brand.Name, m.CreatedAt, m.DeactivatedAt == null))
            .ToPageAsync(page, cancellationToken);
    }

    public Task<List<Option>> GetOptionsAsync(Guid brandId, Guid? chosen = null, CancellationToken cancellationToken = default)
    {
        return Models
            .Where(m => m.BrandId == brandId && (m.DeactivatedAt == null || m.Id == chosen))
            .OrderBy(m => m.Name)
            .Select(m => new Option(m.Id, m.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<BrandModelInput?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Models
            .Where(m => m.Id == id)
            .Select(m => new BrandModelInput
            {
                Name = m.Name,
                BrandId = m.BrandId,
                IsDeactivated = m.DeactivatedAt != null,
                Version = m.Version,
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(BrandModelInput input, CancellationToken cancellationToken = default)
    {
        var model = new BrandModel();
        if (await CheckAsync(model.Id, input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        Apply(input, model);
        Models.Add(model);
        await db.SaveChangesAsync(cancellationToken);
        return model.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, BrandModelInput input, CancellationToken cancellationToken = default)
    {
        if (await Models.SingleOrDefaultAsync(m => m.Id == id, cancellationToken) is not { } model)
        {
            return Error.NotFound("model");
        }

        if (await CheckAsync(id, input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        if (model.BrandId != input.BrandId && await db.Set<Vehicle>().AnyAsync(v => v.BrandModelId == id, cancellationToken))
        {
            return new Error("model_in_use", "There are vehicles of this model, so it cannot move to another brand.", nameof(input.BrandId));
        }

        Apply(input, model);
        return await db.SaveIfUnchangedAsync(model, input.Version, cancellationToken);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(Guid id, BrandModelInput input, CancellationToken cancellationToken)
    {
        var errors = input.Validate();
        if (errors.Count > 0)
        {
            return errors;
        }

        if (!await db.Set<Brand>().AnyAsync(b => b.Id == input.BrandId, cancellationToken))
        {
            return [Error.NotFound("brand", nameof(input.BrandId))];
        }

        var name = input.Name.Trim();
        return await Models.AnyAsync(m => m.BrandId == input.BrandId && m.Name == name && m.Id != id, cancellationToken)
            ? [Error.AlreadyExists("model", name, nameof(input.Name))]
            : errors;
    }

    private void Apply(BrandModelInput input, BrandModel model)
    {
        model.Name = input.Name.Trim();
        model.BrandId = input.BrandId!.Value;
        model.SetActive(!input.IsDeactivated, clock);
    }
}
