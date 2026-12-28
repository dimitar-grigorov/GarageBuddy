using GarageBuddy.Vehicles.Catalogue;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class BrandModelController(BrandModelService models, BrandService brands) : RecordController<BrandModelInput>("model")
{
    [HttpGet]
    public IActionResult Index(Guid? brandId) => View(brandId);

    /// <summary>One page of the table, in the form that the table in the browser expects.</summary>
    [HttpGet]
    public async Task<IActionResult> List(int draw, int skip, int take, string? search, Guid? brandId, CancellationToken cancellationToken)
    {
        var page = await models.ListAsync(new PageRequest(skip, take, search), brandId, cancellationToken);
        return Json(new { draw, recordsTotal = page.Total, recordsFiltered = page.Total, data = page.Items });
    }

    protected override Task<BrandModelInput?> FindAsync(Guid id, CancellationToken cancellationToken) => models.FindAsync(id, cancellationToken);

    protected override Task<Result<Guid>> AddAsync(BrandModelInput input, CancellationToken cancellationToken) =>
        models.CreateAsync(input, cancellationToken);

    protected override Task<Result> UpdateAsync(Guid id, BrandModelInput input, CancellationToken cancellationToken) =>
        models.UpdateAsync(id, input, cancellationToken);

    protected override async Task FillListsAsync(BrandModelInput input, CancellationToken cancellationToken) =>
        ViewBag.Brands = await brands.GetOptionsAsync(input.BrandId, cancellationToken);
}
