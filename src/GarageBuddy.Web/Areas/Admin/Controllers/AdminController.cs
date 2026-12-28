namespace GarageBuddy.Web.Areas.Admin.Controllers;

/// <summary>The pages of the garage, only for those who work in it.</summary>
[Area("Admin")]
[Authorize(Policies.Work)]
public abstract class AdminController : Controller;
