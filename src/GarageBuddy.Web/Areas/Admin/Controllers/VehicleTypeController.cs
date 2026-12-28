using GarageBuddy.Vehicles.Catalogue;
using GarageBuddy.Web.Areas.Admin.Models;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The pages for fuel, gearbox and drive types. The three lists look and work the same.</summary>
[Authorize(Policies.ManageGarage)]
public abstract class VehicleTypeController<T>(VehicleTypeService<T> types, string title, string recordName) : RecordController<VehicleTypeInput>(recordName)
    where T : VehicleType, new()
{
    protected override string FormView => "VehicleType/Form";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View("VehicleType/Index", new VehicleTypesViewModel(title, RecordName, await types.ListAsync(cancellationToken)));

    protected override Task<VehicleTypeInput?> FindAsync(Guid id, CancellationToken cancellationToken) => types.FindAsync(id, cancellationToken);

    protected override Task<Result<Guid>> AddAsync(VehicleTypeInput input, CancellationToken cancellationToken) => types.CreateAsync(input, cancellationToken);

    protected override Task<Result> UpdateAsync(Guid id, VehicleTypeInput input, CancellationToken cancellationToken) =>
        types.UpdateAsync(id, input, cancellationToken);
}
