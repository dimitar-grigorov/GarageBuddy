using GarageBuddy.Application.Garages.Models;
using GarageBuddy.Application.Garages.Services;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The details of the garage, on one page.</summary>
[Authorize(Policies.ManageGarage)]
public sealed class GarageController(GarageService garageService) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken cancellationToken)
    {
        var garage = await garageService.GetForEditAsync(cancellationToken);
        return garage is null ? NotFound() : View(garage);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(GarageInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await garageService.UpdateAsync(input, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The garage was changed.");
        return RedirectToAction(nameof(Edit));
    }
}
