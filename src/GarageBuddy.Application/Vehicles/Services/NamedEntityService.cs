using GarageBuddy.Application.Vehicles.Models;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Vehicles.Services;

/// <summary>For the entities that have nothing but a name: fuel, gearbox and drivetrain types.</summary>
public sealed class NamedEntityService<T>(IGarageDbContext db, TimeProvider clock)
    where T : NamedEntity, new()
{
    private DbSet<T> Entities => db.Set<T>();

    public Task<List<NamedEntityListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Entities
            .OrderBy(e => e.Name)
            .Select(e => new NamedEntityListItem(e.Id, e.Name, e.CreatedAt, e.UpdatedAt, e.DeactivatedAt == null))
            .ToListAsync(cancellationToken);
    }

    public Task<List<SelectOption>> GetOptionsAsync(Guid? selectedId = null, CancellationToken cancellationToken = default) =>
        Entities.ToOptionsAsync(selectedId, cancellationToken);

    public Task<NamedEntityInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Entities
            .Where(e => e.Id == id)
            .Select(e => new NamedEntityInput { Name = e.Name, IsDeactivated = e.DeactivatedAt != null, Version = e.Version })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(NamedEntityInput input, CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(input, existingId: null, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        var entity = new T { Name = input.Name };
        entity.SetActive(!input.IsDeactivated, clock);
        Entities.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, NamedEntityInput input, CancellationToken cancellationToken = default)
    {
        var entity = await Entities.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entity is null)
        {
            return Error.NotFound("type");
        }

        var errors = await ValidateAsync(input, id, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        entity.Name = input.Name;
        entity.SetActive(!input.IsDeactivated, clock);
        return await db.SaveIfUnchangedAsync(entity, input.Version, cancellationToken);
    }

    private async Task<List<Error>> ValidateAsync(NamedEntityInput input, Guid? existingId, CancellationToken cancellationToken)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count == 0 && await Entities.AnyAsync(e => e.Name == input.Name && e.Id != existingId, cancellationToken))
        {
            errors.Add(Error.AlreadyExists("type", input.Name, nameof(input.Name)));
        }

        return errors;
    }
}
