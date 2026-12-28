using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Infrastructure.Installation;
using GarageBuddy.Web.Controllers;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Setup;

/// <summary>Three steps: the code from the log, the database, the garage with its first administrator.</summary>
public sealed class SetupController(
    SetupSession session, DataFolder data, IOptions<DatabaseSettings> given, IOptions<SiteSettings> site, ILoggerFactory loggers, IHostApplicationLifetime lifetime) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (session.IsCompleted)
        {
            context.Result = Done();
        }
        else if (context.ActionDescriptor.RouteValues["action"] is not (nameof(Index) or nameof(Code)) && !session.IsOpenFor(HttpContext))
        {
            context.Result = RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (!session.IsOpenFor(HttpContext))
        {
            return View("Code");
        }

        return RedirectToAction(Database is null ? nameof(ChooseDatabase) : nameof(CreateGarage));
    }

    [HttpPost]
    [EnableRateLimiting(WebDefaults.SecretLimit)]
    public IActionResult Code(string? code)
    {
        if (session.TryOpen(code, HttpContext))
        {
            return RedirectToAction(Database is null ? nameof(ChooseDatabase) : nameof(CreateGarage));
        }

        ModelState.AddModelError(string.Empty, "This is not the code. It changes every time the program starts, so look at the end of the log.");
        return View("Code");
    }

    [HttpGet]
    public IActionResult ChooseDatabase() => given.Value.IsConfigured ? RedirectToAction(nameof(CreateGarage)) : View(new SetupDatabaseInput());

    [HttpPost]
    public async Task<IActionResult> ChooseDatabase(SetupDatabaseInput input, CancellationToken cancellationToken)
    {
        if (given.Value.IsConfigured)
        {
            return RedirectToAction(nameof(CreateGarage));
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var settings = input.ToSettings();
        var state = await DatabaseCheck.RunAsync(settings, cancellationToken);
        if (!state.Succeeded)
        {
            return Refuse(state.Errors[0].Message);
        }

        if (DatabaseCheck.GetUnusableReason(state.Value) is { } reason)
        {
            return Refuse(reason);
        }

        if (state.Value == DatabaseState.GarageBuddy && await GarageInstaller.UseAsync(settings, loggers, i => i.IsInstalledAsync(cancellationToken)))
        {
            await data.SaveSettingsAsync(settings, PublicUrl, cancellationToken);
            return Finish(PublicUrl);
        }

        session.Database = settings;
        return RedirectToAction(nameof(CreateGarage));

        IActionResult Refuse(string reason)
        {
            ModelState.AddModelError(string.Empty, reason);
            return View(input);
        }
    }

    [HttpGet]
    public IActionResult CreateGarage()
    {
        return Database is null
            ? RedirectToAction(nameof(ChooseDatabase))
            : View(new SetupGarageInput { PublicUrl = PublicUrl });
    }

    [HttpPost]
    public async Task<IActionResult> CreateGarage(SetupGarageInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        // A second click must wait. What has begun is finished even if the browser goes away.
        await session.OneAtATime.WaitAsync();
        try
        {
            if (session.IsCompleted)
            {
                return Done();
            }

            // Read once: another window could choose a different one in the meantime.
            if (Database is not { } database)
            {
                return RedirectToAction(nameof(ChooseDatabase));
            }

            await data.SaveSettingsAsync(given.Value.IsConfigured ? null : database, input.PublicUrl);
            var result = await GarageInstaller.UseAsync(database, loggers, async installer =>
            {
                await installer.MigrateAsync();
                return await installer.InstallAsync(input);
            });

            if (result.Succeeded)
            {
                return Finish(input.PublicUrl);
            }

            this.AddErrors(result);
        }
        catch (Exception exception) when (DatabaseCheck.Describe(exception) is { } reason)
        {
            ModelState.AddModelError(string.Empty, reason);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ModelState.AddModelError(string.Empty, $"The settings cannot be written in {data.SettingsFile}. Allow the program to write there.");
        }
        finally
        {
            session.OneAtATime.Release();
        }

        return View(input);
    }

    private DatabaseSettings? Database => given.Value.IsConfigured ? given.Value : session.Database;

    // The address in the settings was put there on purpose. The one in the browser may be only a way to the server.
    private string PublicUrl => site.Value.PublicUrl.TrimToNull() ?? ThisAddress;

    private string ThisAddress => $"{Request.Scheme}://{Request.Host}";

    private ViewResult Done() => View("Done", new SetupDoneViewModel(session.GarageUrl!, IsHere: string.Equals(session.GarageUrl, ThisAddress, StringComparison.OrdinalIgnoreCase)));

    private ViewResult Finish(string url)
    {
        session.GarageUrl = url.TrimEnd('/');

        // The last page still has to load its script and styles from here.
        _ = Task.Delay(TimeSpan.FromSeconds(2)).ContinueWith(_ => lifetime.StopApplication(), TaskScheduler.Default);
        return Done();
    }
}
