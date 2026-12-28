using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles;

public sealed record VehicleTypeListItem(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, DateTimeOffset? DeactivatedAt);

/// <summary>Fuel, gearbox and drive types.</summary>
public sealed class VehicleTypeService<T>(DbContext db, TimeProvider clock)
    where T : VehicleType, new()
{
    private DbSet<T> Types => db.Set<T>();

    public Task<List<VehicleTypeListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Types
            .OrderBy(t => t.Name)
            .Select(t => new VehicleTypeListItem(t.Id, t.Name, t.CreatedAt, t.UpdatedAt, t.DeactivatedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<List<Option>> GetOptionsAsync(Guid? chosen = null, CancellationToken cancellationToken = default)
    {
        return Types
            .Where(t => t.DeactivatedAt == null || t.Id == chosen)
            .OrderBy(t => t.Name)
            .Select(t => new Option(t.Id, t.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<VehicleTypeInput?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Types
            .Where(t => t.Id == id)
            .Select(t => new VehicleTypeInput { Name = t.Name, IsDeactivated = t.DeactivatedAt != null, Version = t.Version })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(VehicleTypeInput input, CancellationToken cancellationToken = default)
    {
        var type = new T();
        if (await CheckAsync(type.Id, input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        Apply(input, type);
        Types.Add(type);
        await db.SaveChangesAsync(cancellationToken);
        return type.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, VehicleTypeInput input, CancellationToken cancellationToken = default)
    {
        if (await Types.SingleOrDefaultAsync(t => t.Id == id, cancellationToken) is not { } type)
        {
            return Error.NotFound("type");
        }

        if (await CheckAsync(id, input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, type);
        return await db.SaveIfUnchangedAsync(type, input.Version, cancellationToken);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(Guid id, VehicleTypeInput input, CancellationToken cancellationToken)
    {
        var errors = input.Validate();
        var name = input.Name.Trim();
        return errors.Count == 0 && await Types.AnyAsync(t => t.Name == name && t.Id != id, cancellationToken)
            ? [Error.AlreadyExists("type", name, nameof(input.Name))]
            : errors;
    }

    private void Apply(VehicleTypeInput input, T type)
    {
        type.Name = input.Name.Trim();
        type.SetActive(!input.IsDeactivated, clock);
    }
}
