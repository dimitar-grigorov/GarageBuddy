namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed record VehicleTypesPage(string Title, string What, IReadOnlyList<VehicleTypeListItem> Types);

/// <summary>The pages for fuel, gearbox and drive types. The three lists look and work the same.</summary>
[Authorize(Policies.ManageGarage)]
public abstract class VehicleTypeController<T>(VehicleTypeService<T> types, string title, string what) : RecordController<VehicleTypeInput>(what)
    where T : VehicleType, new()
{
    protected override string FormView => "VehicleType/Form";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) =>
        View("VehicleType/Index", new VehicleTypesPage(title, What, await types.ListAsync(cancellation)));

    protected override Task<VehicleTypeInput?> FindAsync(Guid id, CancellationToken cancellation) => types.FindAsync(id, cancellation);

    protected override Task<Result<Guid>> AddAsync(VehicleTypeInput input, CancellationToken cancellation) => types.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, VehicleTypeInput input, CancellationToken cancellation) =>
        types.UpdateAsync(id, input, cancellation);
}

public sealed class FuelTypeController(VehicleTypeService<FuelType> types) : VehicleTypeController<FuelType>(types, "Fuel types", "fuel type");

public sealed class GearboxTypeController(VehicleTypeService<GearboxType> types) : VehicleTypeController<GearboxType>(types, "Gearbox types", "gearbox type");

public sealed class DriveTypeController(VehicleTypeService<Vehicles.DriveType> types) : VehicleTypeController<Vehicles.DriveType>(types, "Drive types", "drive type");
