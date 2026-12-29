using GarageBuddy.Application.Customers.Services;
using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Domain.Vehicles;
using GarageBuddy.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class VehicleController(
    VehicleService vehicleService,
    CustomerService customerService,
    BrandService brandService,
    BrandModelService brandModelService,
    NamedEntityService<FuelType> fuelTypeService,
    NamedEntityService<GearboxType> gearboxTypeService,
    NamedEntityService<DrivetrainType> drivetrainTypeService) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await vehicleService.ListAsync(cancellationToken));

    /// <summary>The models of a brand, for vehicleForm.js, when another brand is chosen in the form.</summary>
    [HttpGet]
    public async Task<IActionResult> Models(Guid brandId, CancellationToken cancellationToken) =>
        Json(await brandModelService.GetOptionsAsync(brandId, cancellationToken: cancellationToken));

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

        var result = await vehicleService.CreateAsync(input, cancellationToken);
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
        var input = await vehicleService.GetForEditAsync(id, cancellationToken);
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

        var result = await vehicleService.UpdateAsync(id, input, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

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
        ViewBag.CustomerId = new SelectList(await customerService.GetOptionsAsync(input.CustomerId, cancellationToken), "Id", "Text", input.CustomerId);
        ViewBag.BrandId = new SelectList(await brandService.GetOptionsAsync(input.BrandId, cancellationToken), "Id", "Text", input.BrandId);
        var modelOptions = input.BrandId is null ? [] : await brandModelService.GetOptionsAsync(input.BrandId.Value, input.BrandModelId, cancellationToken);
        ViewBag.BrandModelId = new SelectList(modelOptions, "Id", "Text", input.BrandModelId);
        ViewBag.FuelTypeId = new SelectList(await fuelTypeService.GetOptionsAsync(input.FuelTypeId, cancellationToken), "Id", "Text", input.FuelTypeId);
        ViewBag.GearboxTypeId = new SelectList(await gearboxTypeService.GetOptionsAsync(input.GearboxTypeId, cancellationToken), "Id", "Text", input.GearboxTypeId);
        ViewBag.DrivetrainTypeId = new SelectList(await drivetrainTypeService.GetOptionsAsync(input.DrivetrainTypeId, cancellationToken), "Id", "Text", input.DrivetrainTypeId);
    }
}
