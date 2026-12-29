using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class BrandController(BrandService brandService) : AdminControllerBase
{
    [HttpGet]
    public IActionResult Index() => View();

    /// <summary>One page of the table, for tables.js.</summary>
    [HttpGet]
    public async Task<IActionResult> List(int draw, int skip, int take, string? search, CancellationToken cancellationToken) =>
        TableJson(draw, await brandService.ListAsync(new PageRequest(skip, take, search), cancellationToken));

    [HttpGet]
    public IActionResult Create() => View(new BrandInput());

    [HttpPost]
    public async Task<IActionResult> Create(BrandInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await brandService.CreateAsync(input, cancellationToken);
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
        var input = await brandService.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, BrandInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await brandService.UpdateAsync(id, input, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The brand was changed.");
        return RedirectToAction(nameof(Index));
    }
}
