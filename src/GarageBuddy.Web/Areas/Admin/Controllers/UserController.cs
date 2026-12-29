using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

[Authorize(Policies.ManageUsers)]
public sealed class UserController(UserService userService) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await userService.ListAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => View(new UserInput());

    [HttpPost]
    public async Task<IActionResult> Create(UserInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await userService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The user was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var input = await userService.GetForEditAsync(id);
        return input is null ? NotFound() : View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, UserInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await userService.UpdateAsync(id, input, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The user was changed.");
        return RedirectToAction(nameof(Index));
    }
}
