using GarageBuddy.Application.Customers.Models;
using GarageBuddy.Application.Customers.Services;
using GarageBuddy.Web.Areas.Admin.Controllers.Base;
using GarageBuddy.Web.Controllers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class CustomerController(CustomerService customers, UserService users) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await customers.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var input = new CustomerInput();
        await LoadOptionsAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CustomerInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        var result = await customers.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        this.Notify("The customer was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await customers.GetForEditAsync(id, cancellationToken);
        if (input is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, CustomerInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        var result = await customers.UpdateAsync(id, input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            await LoadOptionsAsync(input, cancellationToken);
            return View(input);
        }

        this.Notify("The customer was changed.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>What the drop-down lists of the form offer.</summary>
    private async Task LoadOptionsAsync(CustomerInput input, CancellationToken cancellationToken) =>
        ViewBag.UserId = new SelectList(await users.GetCustomerOptionsAsync(input.UserId, cancellationToken), "Id", "Text", input.UserId);
}
