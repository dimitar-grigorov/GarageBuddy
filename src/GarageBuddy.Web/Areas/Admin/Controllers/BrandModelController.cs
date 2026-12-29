using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class BrandModelController(BrandModelService brandModelService, BrandService brandService) : AdminControllerBase
{
    /// <summary>All models, or those of one brand.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(Guid? brandId, CancellationToken cancellationToken)
    {
        ViewBag.BrandName = brandId is null ? null : (await brandService.GetForEditAsync(brandId.Value, cancellationToken))?.Name;
        return View(brandId);
    }

    /// <summary>One page of the table, for tables.js.</summary>
    [HttpGet]
    public async Task<IActionResult> List(int draw, int skip, int take, string? search, Guid? brandId, CancellationToken cancellationToken) =>
        TableJson(draw, await brandModelService.ListAsync(new PageRequest(skip, take, search), brandId, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Create(Guid? brandId, CancellationToken cancellationToken)
    {
        var input = new BrandModelInput { BrandId = brandId };
        await LoadOptionsAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(BrandModelInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        var result = await brandModelService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        this.Notify("The model was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await brandModelService.GetForEditAsync(id, cancellationToken);
        if (input is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, BrandModelInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        var result = await brandModelService.UpdateAsync(id, input, cancellationToken);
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

        this.Notify("The model was changed.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>What the drop-down lists of the form offer.</summary>
    private async Task LoadOptionsAsync(BrandModelInput input, CancellationToken cancellationToken) =>
        ViewBag.BrandId = new SelectList(await brandService.GetOptionsAsync(input.BrandId, cancellationToken), "Id", "Text", input.BrandId);
}
