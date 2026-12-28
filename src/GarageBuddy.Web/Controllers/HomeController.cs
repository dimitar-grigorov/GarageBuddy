using Microsoft.AspNetCore.WebUtilities;

namespace GarageBuddy.Web.Controllers;

public sealed record HomePage(IReadOnlyList<BrandModelCount> Brands, GarageInput Garage);

public sealed record ErrorPage(int StatusCode, string Title, string Message);

/// <summary>The public page and the pages for errors.</summary>
[AllowAnonymous]
public sealed class HomeController : Controller
{
    private const int BrandsInChart = 15;

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromServices] BrandService brands, [FromServices] GarageService garages, CancellationToken cancellationToken) =>
        View(new HomePage(await brands.GetLargestAsync(BrandsInChart, cancellationToken), await garages.FindAsync(cancellationToken) ?? new GarageInput()));

    [HttpGet]
    public IActionResult Privacy() => View();

    // Shown in place of a failed request of any kind, therefore no method and no token are required.
    [IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error(int id)
    {
        var message = id switch
        {
            StatusCodes.Status400BadRequest => "The page was open for too long or was changed on the way. Go back, refresh it and try again.",
            StatusCodes.Status403Forbidden => "Your account is not allowed to open this page.",
            StatusCodes.Status404NotFound => "There is no such page or record.",
            StatusCodes.Status429TooManyRequests => "Too many tries. Wait a minute and try again.",
            _ => "Something went wrong. It is written in the log of the program.",
        };

        var title = ReasonPhrases.GetReasonPhrase(id);
        return View(new ErrorPage(id, title.Length > 0 ? title : "Error", message));
    }
}
