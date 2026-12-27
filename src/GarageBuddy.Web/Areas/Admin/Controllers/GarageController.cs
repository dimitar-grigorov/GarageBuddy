using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>One page with the details of the garage. There is no list, because a database belongs to one garage.</summary>
[Authorize(Policies.ManageGarage)]
public sealed class GarageController(GarageService garages) : AdminController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) =>
        await garages.FindAsync(cancellation) is { } garage ? View(garage) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Index(GarageInput input, CancellationToken cancellation)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await garages.UpdateAsync(input, cancellation);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The garage was changed.");
        return RedirectToAction(nameof(Index));
    }
}
