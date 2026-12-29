using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Domain.Vehicles;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

[Authorize(Policies.ManageGarage)]
public sealed class DrivetrainTypeController(NamedEntityService<DrivetrainType> drivetrainTypeService) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await drivetrainTypeService.ListAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => View(new NamedEntityInput());

    [HttpPost]
    public async Task<IActionResult> Create(NamedEntityInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await drivetrainTypeService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The drivetrain type was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await drivetrainTypeService.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, NamedEntityInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await drivetrainTypeService.UpdateAsync(id, input, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The drivetrain type was changed.");
        return RedirectToAction(nameof(Index));
    }
}
