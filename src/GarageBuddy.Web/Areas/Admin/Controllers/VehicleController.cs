namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class VehicleController(
    VehicleService vehicles,
    CustomerService customers,
    BrandService brands,
    BrandModelService models,
    VehicleTypeService<FuelType> fuelTypes,
    VehicleTypeService<GearboxType> gearboxTypes,
    VehicleTypeService<Vehicles.DriveType> driveTypes) : RecordController<VehicleInput>("vehicle")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await vehicles.ListAsync(cancellation));

    /// <summary>The models of a brand, when another brand is chosen in the form.</summary>
    [HttpGet]
    public async Task<IActionResult> Models(Guid brandId, CancellationToken cancellation) =>
        Json(await models.OptionsAsync(brandId, cancellation: cancellation));

    protected override Task<VehicleInput?> FindAsync(Guid id, CancellationToken cancellation) => vehicles.FindAsync(id, cancellation);

    protected override Task<Result<Guid>> AddAsync(VehicleInput input, CancellationToken cancellation) => vehicles.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, VehicleInput input, CancellationToken cancellation) =>
        vehicles.UpdateAsync(id, input, cancellation);

    protected override async Task FillListsAsync(VehicleInput input, CancellationToken cancellation)
    {
        ViewBag.Customers = await customers.OptionsAsync(input.CustomerId, cancellation);
        ViewBag.Brands = await brands.OptionsAsync(input.BrandId, cancellation);
        ViewBag.Models = input.BrandId is { } brand ? await models.OptionsAsync(brand, input.BrandModelId, cancellation) : [];
        ViewBag.FuelTypes = await fuelTypes.OptionsAsync(input.FuelTypeId, cancellation);
        ViewBag.GearboxTypes = await gearboxTypes.OptionsAsync(input.GearboxTypeId, cancellation);
        ViewBag.DriveTypes = await driveTypes.OptionsAsync(input.DriveTypeId, cancellation);
    }
}
