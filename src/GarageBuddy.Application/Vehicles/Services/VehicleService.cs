using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Vehicles.Services;

/// <summary>The vehicles of the customers. Everything chosen for one has to exist, and its model has to be of its brand.</summary>
public sealed class VehicleService(IGarageDbContext db, TimeProvider clock)
{
    public Task<List<VehicleListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        return db.Vehicles
            .OrderBy(v => v.Customer.Name).ThenBy(v => v.RegistrationNumber)
            .Select(v => new VehicleListItem(
                v.Id,
                v.Brand.Name,
                v.BrandModel!.Name,
                v.Customer.Name,
                v.VehicleIdentificationNumber,
                v.RegistrationNumber,
                v.DateOfManufacture,
                v.Description,
                v.DeactivatedAt == null))
            .ToListAsync(cancellationToken);
    }

    public Task<VehicleInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Vehicles
            .Where(v => v.Id == id)
            .Select(v => new VehicleInput
            {
                CustomerId = v.CustomerId,
                BrandId = v.BrandId,
                BrandModelId = v.BrandModelId,
                VehicleIdentificationNumber = v.VehicleIdentificationNumber,
                RegistrationNumber = v.RegistrationNumber,
                DateOfManufacture = v.DateOfManufacture,
                FuelTypeId = v.FuelTypeId,
                GearboxTypeId = v.GearboxTypeId,
                DrivetrainTypeId = v.DrivetrainTypeId,
                EngineCapacity = v.EngineCapacity,
                EngineHorsepower = v.EngineHorsepower,
                Description = v.Description,
                IsDeactivated = v.DeactivatedAt != null,
                Version = v.Version,
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(VehicleInput input, CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(input, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        var vehicle = new Vehicle();
        Apply(input, vehicle);
        vehicle.SetActive(!input.IsDeactivated, clock);
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync(cancellationToken);
        return vehicle.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, VehicleInput input, CancellationToken cancellationToken = default)
    {
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (vehicle is null)
        {
            return Error.NotFound("vehicle");
        }

        var errors = await ValidateAsync(input, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        Apply(input, vehicle);
        vehicle.SetActive(!input.IsDeactivated, clock);
        return await db.SaveIfUnchangedAsync(vehicle, input.Version, cancellationToken);
    }

    private async Task<List<Error>> ValidateAsync(VehicleInput input, CancellationToken cancellationToken)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        if (!await db.Customers.AnyAsync(c => c.Id == input.CustomerId, cancellationToken))
        {
            errors.Add(Error.NotFound("customer", nameof(input.CustomerId)));
        }

        if (!await db.Brands.AnyAsync(b => b.Id == input.BrandId, cancellationToken))
        {
            errors.Add(Error.NotFound("brand", nameof(input.BrandId)));
        }

        if (input.BrandModelId is not null
            && !await db.BrandModels.AnyAsync(m => m.Id == input.BrandModelId && m.BrandId == input.BrandId, cancellationToken))
        {
            errors.Add(new Error("model_of_other_brand", "This model is not of the chosen brand.", nameof(input.BrandModelId)));
        }

        if (input.FuelTypeId is not null && !await db.FuelTypes.AnyAsync(t => t.Id == input.FuelTypeId, cancellationToken))
        {
            errors.Add(Error.NotFound("type", nameof(input.FuelTypeId)));
        }

        if (input.GearboxTypeId is not null && !await db.GearboxTypes.AnyAsync(t => t.Id == input.GearboxTypeId, cancellationToken))
        {
            errors.Add(Error.NotFound("type", nameof(input.GearboxTypeId)));
        }

        if (input.DrivetrainTypeId is not null && !await db.DrivetrainTypes.AnyAsync(t => t.Id == input.DrivetrainTypeId, cancellationToken))
        {
            errors.Add(Error.NotFound("type", nameof(input.DrivetrainTypeId)));
        }

        return errors;
    }

    private static void Apply(VehicleInput input, Vehicle vehicle)
    {
        vehicle.CustomerId = input.CustomerId!.Value;
        vehicle.BrandId = input.BrandId!.Value;
        vehicle.BrandModelId = input.BrandModelId;
        vehicle.VehicleIdentificationNumber = input.VehicleIdentificationNumber;
        vehicle.RegistrationNumber = input.RegistrationNumber;
        vehicle.DateOfManufacture = input.DateOfManufacture;
        vehicle.FuelTypeId = input.FuelTypeId;
        vehicle.GearboxTypeId = input.GearboxTypeId;
        vehicle.DrivetrainTypeId = input.DrivetrainTypeId;
        vehicle.EngineCapacity = input.EngineCapacity;
        vehicle.EngineHorsepower = input.EngineHorsepower;
        vehicle.Description = input.Description;
    }
}
