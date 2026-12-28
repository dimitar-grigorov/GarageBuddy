using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The pages of the garage, only for those who work in it.</summary>
[Area("Admin")]
[Authorize(Policies.Work)]
public abstract class AdminController : Controller;

/// <summary>One form to create and to change a record. A controller only says which service does the work.</summary>
/// <param name="what">What the record is called in messages.</param>
public abstract class RecordController<TInput>(string what) : AdminController
    where TInput : class, new()
{
    private const string Form = nameof(Form);

    [HttpGet]
    public Task<IActionResult> Create(CancellationToken cancellation) => ShowAsync(new TInput(), id: null, cancellation);

    [HttpPost]
    public async Task<IActionResult> Create(TInput input, CancellationToken cancellation)
    {
        return ModelState.IsValid && Accept(await AddAsync(input, cancellation))
            ? Saved("created")
            : await ShowAsync(input, id: null, cancellation);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellation) =>
        await FindAsync(id, cancellation) is { } input ? await ShowAsync(input, id, cancellation) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, TInput input, CancellationToken cancellation)
    {
        return ModelState.IsValid && Accept(await UpdateAsync(id, input, cancellation))
            ? Saved("changed")
            : await ShowAsync(input, id, cancellation);
    }

    protected string What => what;

    protected virtual string FormView => Form;

    protected abstract Task<TInput?> FindAsync(Guid id, CancellationToken cancellation);

    protected abstract Task<Result<Guid>> AddAsync(TInput input, CancellationToken cancellation);

    protected abstract Task<Result> UpdateAsync(Guid id, TInput input, CancellationToken cancellation);

    /// <summary>Fills the drop-down lists of the form.</summary>
    protected virtual Task FillListsAsync(TInput input, CancellationToken cancellation) => Task.CompletedTask;

    private async Task<IActionResult> ShowAsync(TInput input, Guid? id, CancellationToken cancellation)
    {
        ViewData["Title"] = id is null ? $"New {what}" : $"Edit {what}";
        ViewData["IsNew"] = id is null;
        await FillListsAsync(input, cancellation);
        return View(FormView, input);
    }

    private bool Accept(Result result)
    {
        this.AddErrors(result);
        return result.Succeeded;
    }

    private RedirectToActionResult Saved(string done)
    {
        this.Notify($"The {what} was {done}.");
        return RedirectToAction("Index");
    }
}
