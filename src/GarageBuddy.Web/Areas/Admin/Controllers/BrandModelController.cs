namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class BrandModelController(BrandModelService models, BrandService brands) : RecordController<BrandModelInput>("model")
{
    [HttpGet]
    public IActionResult Index(Guid? brandId) => View(brandId);

    /// <summary>One page of the table, in the form that the table in the browser expects.</summary>
    [HttpGet]
    public async Task<IActionResult> List(int draw, int skip, int take, string? search, Guid? brandId, CancellationToken cancellation)
    {
        var page = await models.ListAsync(new PageRequest(skip, take, search), brandId, cancellation);
        return Json(new { draw, recordsTotal = page.Total, recordsFiltered = page.Total, data = page.Items });
    }

    protected override Task<BrandModelInput?> FindAsync(Guid id, CancellationToken cancellation) => models.FindAsync(id, cancellation);

    protected override Task<Result<Guid>> AddAsync(BrandModelInput input, CancellationToken cancellation) =>
        models.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, BrandModelInput input, CancellationToken cancellation) =>
        models.UpdateAsync(id, input, cancellation);

    protected override async Task FillListsAsync(BrandModelInput input, CancellationToken cancellation) =>
        ViewBag.Brands = await brands.OptionsAsync(input.BrandId, cancellation);
}
