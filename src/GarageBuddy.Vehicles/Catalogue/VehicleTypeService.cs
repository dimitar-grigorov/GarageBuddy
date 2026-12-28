using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles;

public sealed record VehicleTypeListItem(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, DateTimeOffset? DeactivatedAt);

/// <summary>Fuel, gearbox and drive types.</summary>
public sealed class VehicleTypeService<T>(DbContext db, TimeProvider clock)
    where T : VehicleType, new()
{
    private DbSet<T> Types => db.Set<T>();

    public Task<List<VehicleTypeListItem>> ListAsync(CancellationToken cancellation = default)
    {
        return Types
            .OrderBy(t => t.Name)
            .Select(t => new VehicleTypeListItem(t.Id, t.Name, t.CreatedAt, t.UpdatedAt, t.DeactivatedAt))
            .ToListAsync(cancellation);
    }

    public Task<List<Option>> OptionsAsync(Guid? chosen = null, CancellationToken cancellation = default)
    {
        return Types
            .Where(t => t.DeactivatedAt == null || t.Id == chosen)
            .OrderBy(t => t.Name)
            .Select(t => new Option(t.Id, t.Name))
            .ToListAsync(cancellation);
    }

    public Task<VehicleTypeInput?> FindAsync(Guid id, CancellationToken cancellation = default)
    {
        return Types
            .Where(t => t.Id == id)
            .Select(t => new VehicleTypeInput { Name = t.Name, IsDeactivated = t.DeactivatedAt != null, Version = t.Version })
            .SingleOrDefaultAsync(cancellation);
    }

    public async Task<Result<Guid>> CreateAsync(VehicleTypeInput input, CancellationToken cancellation = default)
    {
        var type = new T();
        if (await CheckAsync(type.Id, input, cancellation) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        Apply(input, type);
        Types.Add(type);
        await db.SaveChangesAsync(cancellation);
        return type.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, VehicleTypeInput input, CancellationToken cancellation = default)
    {
        if (await Types.SingleOrDefaultAsync(t => t.Id == id, cancellation) is not { } type)
        {
            return Error.NotFound("type");
        }

        if (await CheckAsync(id, input, cancellation) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, type);
        return await db.SaveIfUnchangedAsync(type, input.Version, cancellation);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(Guid id, VehicleTypeInput input, CancellationToken cancellation)
    {
        var errors = input.Validate();
        var name = input.Name.Trim();
        return errors.Count == 0 && await Types.AnyAsync(t => t.Name == name && t.Id != id, cancellation)
            ? [Error.AlreadyExists("type", name, nameof(input.Name))]
            : errors;
    }

    private void Apply(VehicleTypeInput input, T type)
    {
        type.Name = input.Name.Trim();
        type.SetActive(!input.IsDeactivated, clock);
    }
}
