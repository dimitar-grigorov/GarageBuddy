using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Settings;

public sealed record GarageListItem(
    Guid Id, string Name, string? Address, string? Email, string? Phone, string? ImageUrl, string? WorkingHours, string? Description, bool IsActive);

public sealed class GarageService(DbContext db, TimeProvider clock)
{
    private DbSet<Garage> Garages => db.Set<Garage>();

    public Task<List<GarageListItem>> ListAsync(CancellationToken cancellation = default) => Garages
        .OrderBy(g => g.Name)
        .Select(g => new GarageListItem(
            g.Id, g.Name, g.Address, g.Email, g.Phone, g.ImageUrl, g.WorkingHours, g.Description, g.DeactivatedAt == null))
        .ToListAsync(cancellation);

    public Task<GarageInput?> FindAsync(Guid id, CancellationToken cancellation = default) => Garages
        .Where(g => g.Id == id)
        .Select(g => new GarageInput
        {
            Name = g.Name,
            Address = g.Address,
            Email = g.Email,
            Phone = g.Phone,
            ImageUrl = g.ImageUrl,
            WorkingHours = g.WorkingHours,
            Description = g.Description,
            Coordinates = g.Coordinates,
            IsDeactivated = g.DeactivatedAt != null,
            Version = g.Version,
        })
        .SingleOrDefaultAsync(cancellation);

    /// <summary>Where the active garage is, or null when that is not entered.</summary>
    public Task<string?> ActiveCoordinatesAsync(CancellationToken cancellation = default) =>
        Garages.Active().Select(g => g.Coordinates).FirstOrDefaultAsync(cancellation);

    public async Task<Result<Guid>> CreateAsync(GarageInput input, CancellationToken cancellation = default)
    {
        var garage = new Garage();
        if (await CheckAsync(garage.Id, input, cancellation) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        Apply(input, garage);
        Garages.Add(garage);
        await db.SaveChangesAsync(cancellation);
        return garage.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, GarageInput input, CancellationToken cancellation = default)
    {
        if (await Garages.SingleOrDefaultAsync(g => g.Id == id, cancellation) is not { } garage)
        {
            return Error.NotFound("garage");
        }

        if (await CheckAsync(id, input, cancellation) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, garage);
        return await db.SaveChangesAsync(garage, input.Version, cancellation);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(Guid id, GarageInput input, CancellationToken cancellation)
    {
        var errors = input.Validate();
        return errors.Count == 0 && !input.IsDeactivated && await Garages.Active().AnyAsync(g => g.Id != id, cancellation)
            ? [new Error("one_active_garage", "There can be only one active garage. Deactivate the other one first.")]
            : errors;
    }

    private void Apply(GarageInput input, Garage garage)
    {
        garage.Name = input.Name.Trim();
        garage.Address = input.Address.Clean();
        garage.Email = input.Email.Clean();
        garage.Phone = input.Phone.Clean();
        garage.ImageUrl = input.ImageUrl.Clean();
        garage.WorkingHours = input.WorkingHours.Clean();
        garage.Description = input.Description.Clean();
        garage.Coordinates = input.Coordinates.Clean();
        garage.SetActive(!input.IsDeactivated, clock);
    }
}
