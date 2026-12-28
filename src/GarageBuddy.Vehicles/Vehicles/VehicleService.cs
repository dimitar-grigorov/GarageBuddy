using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles;

public sealed record VehicleListItem(
    Guid Id,
    string BrandName,
    string? ModelName,
    string CustomerName,
    string? VehicleIdentificationNumber,
    string? RegistrationNumber,
    DateOnly? DateOfManufacture,
    string? Description,
    bool IsActive);

/// <summary>The vehicles of the customers.</summary>
public sealed class VehicleService(DbContext db, TimeProvider clock)
{
    private DbSet<Vehicle> Vehicles => db.Set<Vehicle>();

    public Task<List<VehicleListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Vehicles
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

    public Task<VehicleInput?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Vehicles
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
                DriveTypeId = v.DriveTypeId,
                EngineCapacity = v.EngineCapacity,
                EngineHorsePower = v.EngineHorsePower,
                Description = v.Description,
                IsDeactivated = v.DeactivatedAt != null,
                Version = v.Version,
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(VehicleInput input, CancellationToken cancellationToken = default)
    {
        if (await CheckAsync(input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        var vehicle = new Vehicle();
        Apply(input, vehicle);
        Vehicles.Add(vehicle);
        await db.SaveChangesAsync(cancellationToken);
        return vehicle.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, VehicleInput input, CancellationToken cancellationToken = default)
    {
        if (await Vehicles.SingleOrDefaultAsync(v => v.Id == id, cancellationToken) is not { } vehicle)
        {
            return Error.NotFound("vehicle");
        }

        if (await CheckAsync(input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, vehicle);
        return await db.SaveIfUnchangedAsync(vehicle, input.Version, cancellationToken);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(VehicleInput input, CancellationToken cancellationToken)
    {
        var errors = input.Validate().ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        if (!await db.Set<Customer>().AnyAsync(c => c.Id == input.CustomerId, cancellationToken))
        {
            errors.Add(Error.NotFound("customer", nameof(input.CustomerId)));
        }

        if (!await db.Set<Brand>().AnyAsync(b => b.Id == input.BrandId, cancellationToken))
        {
            errors.Add(Error.NotFound("brand", nameof(input.BrandId)));
        }

        if (input.BrandModelId is { } model
            && !await db.Set<BrandModel>().AnyAsync(m => m.Id == model && m.BrandId == input.BrandId, cancellationToken))
        {
            errors.Add(new Error("model_of_other_brand", "This model is not of the chosen brand.", nameof(input.BrandModelId)));
        }

        await CheckTypeAsync<FuelType>(input.FuelTypeId, nameof(input.FuelTypeId));
        await CheckTypeAsync<GearboxType>(input.GearboxTypeId, nameof(input.GearboxTypeId));
        await CheckTypeAsync<DriveType>(input.DriveTypeId, nameof(input.DriveTypeId));
        return errors;

        async Task CheckTypeAsync<T>(Guid? id, string field)
            where T : VehicleType
        {
            if (id is not null && !await db.Set<T>().AnyAsync(t => t.Id == id, cancellationToken))
            {
                errors.Add(Error.NotFound("type", field));
            }
        }
    }

    private void Apply(VehicleInput input, Vehicle vehicle)
    {
        vehicle.CustomerId = input.CustomerId!.Value;
        vehicle.BrandId = input.BrandId!.Value;
        vehicle.BrandModelId = input.BrandModelId;
        vehicle.VehicleIdentificationNumber = input.VehicleIdentificationNumber.TrimToNull();
        vehicle.RegistrationNumber = input.RegistrationNumber.TrimToNull();
        vehicle.DateOfManufacture = input.DateOfManufacture;
        vehicle.FuelTypeId = input.FuelTypeId;
        vehicle.GearboxTypeId = input.GearboxTypeId;
        vehicle.DriveTypeId = input.DriveTypeId;
        vehicle.EngineCapacity = input.EngineCapacity;
        vehicle.EngineHorsePower = input.EngineHorsePower;
        vehicle.Description = input.Description.TrimToNull();
        vehicle.SetActive(!input.IsDeactivated, clock);
    }
}
