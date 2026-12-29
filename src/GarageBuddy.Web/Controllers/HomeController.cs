using GarageBuddy.Application.Garages.Services;
using GarageBuddy.Application.Vehicles.Services;
using GarageBuddy.Web.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace GarageBuddy.Web.Controllers;

/// <summary>The public page and the pages for errors.</summary>
[AllowAnonymous]
public sealed class HomeController(BrandService brandService, GarageService garageService) : Controller
{
    private const int BrandsInChart = 15;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var brands = await brandService.GetTopByModelCountAsync(BrandsInChart, cancellationToken);
        var garage = await garageService.GetDetailsAsync(cancellationToken);
        return View(new HomeViewModel(brands, garage));
    }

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
            _ => "Something went wrong. The details are in the program's log.",
        };

        var title = ReasonPhrases.GetReasonPhrase(id);
        return View(new ErrorViewModel(id, title.Length > 0 ? title : "Error", message));
    }
}
