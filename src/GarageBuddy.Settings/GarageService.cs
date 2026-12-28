using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Settings;

/// <summary>Reads and changes the details of the garage.</summary>
public sealed class GarageService(DbContext db)
{
    private IQueryable<Garage> TheGarage => db.Set<Garage>().OrderBy(g => g.CreatedAt).Take(1);

    /// <summary>Null only while the garage is being set up.</summary>
    public Task<GarageInput?> FindAsync(CancellationToken cancellationToken = default)
    {
        return TheGarage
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
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>For the setup. Later the garage is only changed.</summary>
    public async Task<Result> CreateAsync(GarageInput input, CancellationToken cancellationToken = default)
    {
        if (input.Validate() is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        if (await TheGarage.AnyAsync(cancellationToken))
        {
            return new Error("one_garage", "This database already belongs to a garage.");
        }

        var garage = new Garage();
        Apply(input, garage);
        db.Add(garage);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<Result> UpdateAsync(GarageInput input, CancellationToken cancellationToken = default)
    {
        if (await TheGarage.SingleOrDefaultAsync(cancellationToken) is not { } garage)
        {
            return Error.NotFound("garage");
        }

        if (input.Validate() is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, garage);
        return await db.SaveIfUnchangedAsync(garage, input.Version, cancellationToken);
    }

    private static void Apply(GarageInput input, Garage garage)
    {
        garage.Name = input.Name.Trim();
        garage.Address = input.Address.TrimToNull();
        garage.Email = input.Email.TrimToNull();
        garage.Phone = input.Phone.TrimToNull();
        garage.ImageUrl = input.ImageUrl.TrimToNull();
        garage.WorkingHours = input.WorkingHours.TrimToNull();
        garage.Description = input.Description.TrimToNull();
        garage.Coordinates = input.Coordinates.TrimToNull();
    }
}
