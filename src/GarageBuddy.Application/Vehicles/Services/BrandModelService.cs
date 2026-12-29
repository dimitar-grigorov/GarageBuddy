using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Vehicles.Services;

/// <summary>The models of each brand. A model with vehicles stays with its brand.</summary>
public sealed class BrandModelService(IGarageDbContext db, TimeProvider clock)
{
    public Task<PagedList<BrandModelListItem>> ListAsync(PageRequest request, Guid? brandId = null, CancellationToken cancellationToken = default)
    {
        IQueryable<BrandModel> models = db.BrandModels;
        if (brandId is not null)
        {
            models = models.Where(m => m.BrandId == brandId);
        }

        if (request.Search is not null)
        {
            models = models.Where(m => m.Name.Contains(request.Search) || m.Brand.Name.Contains(request.Search));
        }

        return models
            .OrderBy(m => m.Name).ThenBy(m => m.Brand.Name).ThenBy(m => m.Id)
            .Select(m => new BrandModelListItem(m.Id, m.Name, m.Brand.Name, m.CreatedAt, m.DeactivatedAt == null))
            .ToPagedListAsync(request, cancellationToken);
    }

    public Task<List<SelectOption>> GetOptionsAsync(Guid brandId, Guid? selectedId = null, CancellationToken cancellationToken = default) =>
        db.BrandModels.Where(m => m.BrandId == brandId).ToOptionsAsync(selectedId, cancellationToken);

    public Task<BrandModelInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.BrandModels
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
        var errors = await ValidateAsync(input, existingId: null, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        var model = new BrandModel { BrandId = input.BrandId!.Value, Name = input.Name };
        model.SetActive(!input.IsDeactivated, clock);
        db.BrandModels.Add(model);
        await db.SaveChangesAsync(cancellationToken);
        return model.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, BrandModelInput input, CancellationToken cancellationToken = default)
    {
        var model = await db.BrandModels.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (model is null)
        {
            return Error.NotFound("model");
        }

        var errors = await ValidateAsync(input, id, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        model.BrandId = input.BrandId!.Value;
        model.Name = input.Name;
        model.SetActive(!input.IsDeactivated, clock);
        return await db.SaveIfUnchangedAsync(model, input.Version, cancellationToken);
    }

    private async Task<List<Error>> ValidateAsync(BrandModelInput input, Guid? existingId, CancellationToken cancellationToken)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        if (!await db.Brands.AnyAsync(b => b.Id == input.BrandId, cancellationToken))
        {
            return [Error.NotFound("brand", nameof(input.BrandId))];
        }

        if (await db.BrandModels.AnyAsync(m => m.BrandId == input.BrandId && m.Name == input.Name && m.Id != existingId, cancellationToken))
        {
            return [Error.AlreadyExists("model", input.Name, nameof(input.Name))];
        }

        // A vehicle has a brand and a model, and they have to stay together.
        if (existingId is not null
            && await db.Vehicles.AnyAsync(v => v.BrandModelId == existingId && v.BrandModel!.BrandId != input.BrandId, cancellationToken))
        {
            return [new Error("model_in_use", "There are vehicles of this model, so it cannot move to another brand.", nameof(input.BrandId))];
        }

        return [];
    }
}
