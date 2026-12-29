using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Web.Areas.Admin.Controllers.Base;
using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class BrandController(BrandService brands) : AdminControllerBase
{
    [HttpGet]
    public IActionResult Index() => View();

    /// <summary>One page of the table, for tables.js.</summary>
    [HttpGet]
    public async Task<IActionResult> List(int draw, int skip, int take, string? search, CancellationToken cancellationToken) =>
        TableJson(draw, await brands.ListAsync(new PageRequest(skip, take, search), cancellationToken));

    [HttpGet]
    public IActionResult Create() => View(new BrandInput());

    [HttpPost]
    public async Task<IActionResult> Create(BrandInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await brands.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The brand was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await brands.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, BrandInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await brands.UpdateAsync(id, input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The brand was changed.");
        return RedirectToAction(nameof(Index));
    }
}
