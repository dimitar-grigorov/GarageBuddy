using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Settings;

public sealed class GarageService(DbContext db)
{
    private IQueryable<Garage> TheGarage => db.Set<Garage>().OrderBy(g => g.CreatedAt).Take(1);

    /// <summary>Null only while the garage is being set up.</summary>
    public Task<GarageInput?> FindAsync(CancellationToken cancellation = default) => TheGarage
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
            Version = g.Version,
        })
        .SingleOrDefaultAsync(cancellation);

    /// <summary>Where the garage is, or null when that is not entered.</summary>
    public Task<string?> CoordinatesAsync(CancellationToken cancellation = default) =>
        TheGarage.Select(g => g.Coordinates).SingleOrDefaultAsync(cancellation);

    /// <summary>For the setup. Later the garage is only changed.</summary>
    public async Task<Result> CreateAsync(GarageInput input, CancellationToken cancellation = default)
    {
        if (input.Validate() is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        if (await TheGarage.AnyAsync(cancellation))
        {
            return new Error("one_garage", "This database already belongs to a garage.");
        }

        var garage = new Garage();
        Apply(input, garage);
        db.Add(garage);
        await db.SaveChangesAsync(cancellation);
        return Result.Success;
    }

    public async Task<Result> UpdateAsync(GarageInput input, CancellationToken cancellation = default)
    {
        if (await TheGarage.SingleOrDefaultAsync(cancellation) is not { } garage)
        {
            return Error.NotFound("garage");
        }

        if (input.Validate() is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, garage);
        return await db.SaveChangesAsync(garage, input.Version, cancellation);
    }

    private static void Apply(GarageInput input, Garage garage)
    {
        garage.Name = input.Name.Trim();
        garage.Address = input.Address.Clean();
        garage.Email = input.Email.Clean();
        garage.Phone = input.Phone.Clean();
        garage.ImageUrl = input.ImageUrl.Clean();
        garage.WorkingHours = input.WorkingHours.Clean();
        garage.Description = input.Description.Clean();
        garage.Coordinates = input.Coordinates.Clean();
    }
}
