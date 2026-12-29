using GarageBuddy.Application.Garages.Models;
using GarageBuddy.Domain.Garages;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Garages.Services;

/// <summary>Reads and changes the details of the garage.</summary>
public sealed class GarageService(IGarageDbContext db)
{
    private IQueryable<Garage> CurrentGarage => db.Garages.OrderBy(g => g.CreatedAt).Take(1);

    /// <summary>Null only while the garage is being set up.</summary>
    public Task<GarageDetails?> GetDetailsAsync(CancellationToken cancellationToken = default)
    {
        return CurrentGarage
            .Select(g => new GarageDetails(g.Name, g.Address, g.Phone, g.WorkingHours, g.Coordinates))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<GarageInput?> GetForEditAsync(CancellationToken cancellationToken = default)
    {
        return CurrentGarage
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
        var errors = InputValidator.Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        if (await CurrentGarage.AnyAsync(cancellationToken))
        {
            return new Error("one_garage", "This database already belongs to a garage.");
        }

        var garage = new Garage();
        Apply(input, garage);
        db.Garages.Add(garage);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<Result> UpdateAsync(GarageInput input, CancellationToken cancellationToken = default)
    {
        var garage = await CurrentGarage.SingleOrDefaultAsync(cancellationToken);
        if (garage is null)
        {
            return Error.NotFound("garage");
        }

        var errors = InputValidator.Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        Apply(input, garage);
        return await db.SaveIfUnchangedAsync(garage, input.Version, cancellationToken);
    }

    private static void Apply(GarageInput input, Garage garage)
    {
        garage.Name = input.Name;
        garage.Address = input.Address;
        garage.Email = input.Email;
        garage.Phone = input.Phone;
        garage.ImageUrl = input.ImageUrl;
        garage.WorkingHours = input.WorkingHours;
        garage.Description = input.Description;
        garage.Coordinates = input.Coordinates;
    }
}
