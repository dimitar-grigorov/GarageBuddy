using GarageBuddy.Vehicles.Catalogue;
using GarageBuddy.Vehicles.Customers;
using DriveType = GarageBuddy.Vehicles.Catalogue.DriveType;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class VehicleController(
    VehicleService vehicles,
    CustomerService customers,
    BrandService brands,
    BrandModelService models,
    VehicleTypeService<FuelType> fuelTypes,
    VehicleTypeService<GearboxType> gearboxTypes,
    VehicleTypeService<DriveType> driveTypes) : RecordController<VehicleInput>("vehicle")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await vehicles.ListAsync(cancellationToken));

    /// <summary>The models of a brand, when another brand is chosen in the form.</summary>
    [HttpGet]
    public async Task<IActionResult> Models(Guid brandId, CancellationToken cancellationToken) =>
        Json(await models.GetOptionsAsync(brandId, cancellationToken: cancellationToken));

    protected override Task<VehicleInput?> FindAsync(Guid id, CancellationToken cancellationToken) => vehicles.FindAsync(id, cancellationToken);

    protected override Task<Result<Guid>> AddAsync(VehicleInput input, CancellationToken cancellationToken) => vehicles.CreateAsync(input, cancellationToken);

    protected override Task<Result> UpdateAsync(Guid id, VehicleInput input, CancellationToken cancellationToken) =>
        vehicles.UpdateAsync(id, input, cancellationToken);

    protected override async Task FillListsAsync(VehicleInput input, CancellationToken cancellationToken)
    {
        ViewBag.Customers = await customers.GetOptionsAsync(input.CustomerId, cancellationToken);
        ViewBag.Brands = await brands.GetOptionsAsync(input.BrandId, cancellationToken);
        ViewBag.Models = input.BrandId is { } brand ? await models.GetOptionsAsync(brand, input.BrandModelId, cancellationToken) : [];
        ViewBag.FuelTypes = await fuelTypes.GetOptionsAsync(input.FuelTypeId, cancellationToken);
        ViewBag.GearboxTypes = await gearboxTypes.GetOptionsAsync(input.GearboxTypeId, cancellationToken);
        ViewBag.DriveTypes = await driveTypes.GetOptionsAsync(input.DriveTypeId, cancellationToken);
    }
}
