using GarageBuddy.Web.Controllers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The pages of the garage, only for those who work in it.</summary>
[Area("Admin")]
[Authorize(Policies.Work)]
public abstract class AdminController : Controller;

/// <summary>One form to create and to change a record. A controller only says which service does the work.</summary>
/// <param name="recordName">What the record is called in messages.</param>
public abstract class RecordController<TInput>(string recordName) : AdminController
    where TInput : class, new()
{
    private const string Form = nameof(Form);

    [HttpGet]
    public Task<IActionResult> Create(CancellationToken cancellationToken) => ShowAsync(new TInput(), id: null, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> Create(TInput input, CancellationToken cancellationToken)
    {
        return ModelState.IsValid && Accept(await AddAsync(input, cancellationToken))
            ? RedirectAfterSave("created")
            : await ShowAsync(input, id: null, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken) =>
        await FindAsync(id, cancellationToken) is { } input ? await ShowAsync(input, id, cancellationToken) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, TInput input, CancellationToken cancellationToken)
    {
        return ModelState.IsValid && Accept(await UpdateAsync(id, input, cancellationToken))
            ? RedirectAfterSave("changed")
            : await ShowAsync(input, id, cancellationToken);
    }

    protected string RecordName => recordName;

    protected virtual string FormView => Form;

    protected abstract Task<TInput?> FindAsync(Guid id, CancellationToken cancellationToken);

    protected abstract Task<Result<Guid>> AddAsync(TInput input, CancellationToken cancellationToken);

    protected abstract Task<Result> UpdateAsync(Guid id, TInput input, CancellationToken cancellationToken);

    /// <summary>Fills the drop-down lists of the form.</summary>
    protected virtual Task FillListsAsync(TInput input, CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task<IActionResult> ShowAsync(TInput input, Guid? id, CancellationToken cancellationToken)
    {
        ViewData["Title"] = id is null ? $"New {recordName}" : $"Edit {recordName}";
        ViewData["IsNew"] = id is null;
        await FillListsAsync(input, cancellationToken);
        return View(FormView, input);
    }

    private bool Accept(Result result)
    {
        this.AddErrors(result);
        return result.Succeeded;
    }

    private RedirectToActionResult RedirectAfterSave(string done)
    {
        this.Notify($"The {recordName} was {done}.");
        return RedirectToAction("Index");
    }
}
