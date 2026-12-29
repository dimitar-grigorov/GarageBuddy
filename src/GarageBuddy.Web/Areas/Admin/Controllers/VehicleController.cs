using GarageBuddy.Application.Customers.Services;
using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Domain.Vehicles;
using GarageBuddy.Web.Areas.Admin.Controllers.Base;
using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class VehicleController(
    VehicleService vehicles,
    CustomerService customers,
    BrandService brands,
    BrandModelService models,
    NamedEntityService<FuelType> fuelTypes,
    NamedEntityService<GearboxType> gearboxTypes,
    NamedEntityService<DrivetrainType> drivetrainTypes) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await vehicles.ListAsync(cancellationToken));

    /// <summary>The models of a brand, for vehicleForm.js, when another brand is chosen in the form.</summary>
    [HttpGet]
    public async Task<IActionResult> Models(Guid brandId, CancellationToken cancellationToken) =>
        Json(await models.GetOptionsAsync(brandId, cancellationToken: cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var input = new VehicleInput();
        await LoadOptionsAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(VehicleInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        var result = await vehicles.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        this.Notify("The vehicle was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await vehicles.GetForEditAsync(id, cancellationToken);
        if (input is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, VehicleInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        var result = await vehicles.UpdateAsync(id, input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        this.Notify("The vehicle was changed.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>What the drop-down lists of the form offer.</summary>
    private async Task LoadOptionsAsync(VehicleInput input, CancellationToken cancellationToken)
    {
        ViewData["Customers"] = await customers.GetOptionsAsync(input.CustomerId, cancellationToken);
        ViewData["Brands"] = await brands.GetOptionsAsync(input.BrandId, cancellationToken);
        ViewData["Models"] = input.BrandId is null ? [] : await models.GetOptionsAsync(input.BrandId.Value, input.BrandModelId, cancellationToken);
        ViewData["FuelTypes"] = await fuelTypes.GetOptionsAsync(input.FuelTypeId, cancellationToken);
        ViewData["GearboxTypes"] = await gearboxTypes.GetOptionsAsync(input.GearboxTypeId, cancellationToken);
        ViewData["DrivetrainTypes"] = await drivetrainTypes.GetOptionsAsync(input.DrivetrainTypeId, cancellationToken);
    }
}
