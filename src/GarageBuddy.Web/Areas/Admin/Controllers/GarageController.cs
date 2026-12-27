namespace GarageBuddy.Web.Areas.Admin.Controllers;

[Authorize(Policies.ManageGarage)]
public sealed class GarageController(GarageService garages) : RecordController<GarageInput>("garage")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await garages.ListAsync(cancellation));

    protected override Task<GarageInput?> FindAsync(Guid id, CancellationToken cancellation) => garages.FindAsync(id, cancellation);

    protected override Task<Result<Guid>> AddAsync(GarageInput input, CancellationToken cancellation) => garages.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, GarageInput input, CancellationToken cancellation) =>
        garages.UpdateAsync(id, input, cancellation);
}
