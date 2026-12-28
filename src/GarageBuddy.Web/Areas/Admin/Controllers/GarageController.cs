using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The details of the garage, on one page.</summary>
[Authorize(Policies.ManageGarage)]
public sealed class GarageController(GarageService garages) : AdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        await garages.FindAsync(cancellationToken) is { } garage ? View(garage) : NotFound();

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
