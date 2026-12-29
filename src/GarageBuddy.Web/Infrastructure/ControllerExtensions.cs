namespace GarageBuddy.Web.Infrastructure;

/// <summary>Errors and messages, shown in the same way by every controller.</summary>
internal static class ControllerExtensions
{
    public const string SuccessKey = "Success";

    /// <summary>Shows each error next to its field, or above the form when the page has no such field.</summary>
    public static void AddErrors(this Controller controller, Result result)
    {
        foreach (var error in result.Errors)
        {
            var isOnPage = error.Field is not null && controller.ModelState.ContainsKey(error.Field);
            controller.ModelState.AddModelError(isOnPage ? error.Field! : string.Empty, error.Message);
        }
    }

    /// <summary>A short message on the next page.</summary>
    public static void Notify(this Controller controller, string message) => controller.TempData[SuccessKey] = message;
}
