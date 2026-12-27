namespace GarageBuddy.Web.Controllers;

/// <summary>What every controller tells the person in the same way.</summary>
internal static class ControllerExtensions
{
    public const string SuccessKey = "Success";

    /// <summary>Shows what the module refused, next to the field it is about.</summary>
    public static void AddErrors(this Controller controller, Result result)
    {
        foreach (var error in result.Errors)
        {
            var known = error.Field is not null && controller.ModelState.ContainsKey(error.Field);
            controller.ModelState.AddModelError(known ? error.Field! : string.Empty, error.Message);
        }
    }

    /// <summary>A short message on the next page.</summary>
    public static void Notify(this Controller controller, string message) => controller.TempData[SuccessKey] = message;
}
