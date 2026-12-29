using GarageBuddy.Application.Garages.Models;
using GarageBuddy.Application.Garages.Services;
using GarageBuddy.Web.Areas.Admin.Controllers.Base;
using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The details of the garage, on one page.</summary>
[Authorize(Policies.ManageGarage)]
public sealed class GarageController(GarageService garages) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var garage = await garages.GetForEditAsync(cancellationToken);
        return garage is null ? NotFound() : View(garage);
    }

    [HttpPost]
    public async Task<IActionResult> Index(GarageInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await garages.UpdateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The garage was changed.");
        return RedirectToAction(nameof(Index));
    }
}
