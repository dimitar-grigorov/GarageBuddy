namespace GarageBuddy.Web.Areas.Admin.Controllers.Base;

/// <summary>The pages for the people who work in the garage.</summary>
[Area("Admin")]
[Authorize(Policies.WorkInGarage)]
public abstract class AdminControllerBase : Controller
{
    /// <summary>One page of a long table, with the names that DataTables in tables.js expects.</summary>
    protected JsonResult TableJson<T>(int draw, PagedList<T> page) =>
        Json(new { draw, recordsTotal = page.Total, recordsFiltered = page.Total, data = page.Items });
}
