using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

[Authorize(Policies.ManageUsers)]
public sealed class UserController(UserService users) : AdminController
{
    private const string Form = nameof(Form);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await users.ListAsync(cancellation));

    [HttpGet]
    public IActionResult Create() => Show(new UserInput(), isNew: true);

    [HttpPost]
    public async Task<IActionResult> Create(UserInput input, CancellationToken cancellation) =>
        ModelState.IsValid && Accept(await users.CreateAsync(input, cancellation)) ? Saved("created") : Show(input, isNew: true);

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellation) =>
        await users.FindAsync(id, cancellation) is { } input ? Show(input, isNew: false) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, UserInput input, CancellationToken cancellation) =>
        ModelState.IsValid && Accept(await users.UpdateAsync(id, input, cancellation)) ? Saved("changed") : Show(input, isNew: false);

    private ViewResult Show(UserInput input, bool isNew)
    {
        ViewData["Title"] = isNew ? "New user" : "Edit user";
        ViewData["IsNew"] = isNew;
        return View(Form, input);
    }

    private bool Accept(Result result)
    {
        this.AddErrors(result);
        return result.Succeeded;
    }

    private RedirectToActionResult Saved(string done)
    {
        this.Notify($"The user was {done}.");
        return RedirectToAction(nameof(Index));
    }
}
