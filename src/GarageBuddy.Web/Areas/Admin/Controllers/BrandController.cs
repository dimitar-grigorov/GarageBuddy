namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class BrandController(BrandService brands) : RecordController<BrandInput>("brand")
{
    [HttpGet]
    public IActionResult Index() => View();

    /// <summary>One page of the table, in the form that the table in the browser expects.</summary>
    [HttpGet]
    public async Task<IActionResult> List(int draw, int skip, int take, string? search, CancellationToken cancellation)
    {
        var page = await brands.ListAsync(new PageRequest(skip, take, search), cancellation);
        return Json(new { draw, recordsTotal = page.Total, recordsFiltered = page.Total, data = page.Items });
    }

    protected override Task<BrandInput?> FindAsync(Guid id, CancellationToken cancellation) => brands.FindAsync(id, cancellation);

    protected override Task<Result<Guid>> AddAsync(BrandInput input, CancellationToken cancellation) => brands.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, BrandInput input, CancellationToken cancellation) =>
        brands.UpdateAsync(id, input, cancellation);
}
