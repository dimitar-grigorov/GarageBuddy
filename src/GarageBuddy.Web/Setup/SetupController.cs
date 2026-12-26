using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Controllers;

/// <summary>Three steps: the code from the log, the database, the garage with its first administrator.</summary>
public sealed class SetupController(
    SetupSession session, DataFolder data, IOptions<DatabaseSettings> given, ILoggerFactory loggers, IHostApplicationLifetime lifetime) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (session.IsCompleted)
        {
            context.Result = View("Done");
        }
        else if (context.ActionDescriptor.RouteValues["action"] is not (nameof(Index) or nameof(Code)) && !session.IsOpenFor(HttpContext))
        {
            context.Result = RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public IActionResult Index() => !session.IsOpenFor(HttpContext) ? View("Code")
        : RedirectToAction(Database is null ? nameof(ChooseDatabase) : nameof(CreateGarage));

    [HttpPost]
    [EnableRateLimiting(WebParts.SecretLimit)]
    public IActionResult Code(string? code)
    {
        if (session.Open(code, HttpContext))
        {
            return RedirectToAction(Database is null ? nameof(ChooseDatabase) : nameof(CreateGarage));
        }

        ModelState.AddModelError(string.Empty, "This is not the code. It changes every time the program starts, so look at the end of the log.");
        return View("Code");
    }

    [HttpGet]
    public IActionResult ChooseDatabase() => given.Value.IsConfigured ? RedirectToAction(nameof(CreateGarage)) : View(new SetupDatabaseInput());

    [HttpPost]
    public async Task<IActionResult> ChooseDatabase(SetupDatabaseInput input, CancellationToken cancellation)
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
        var state = await DatabaseCheck.RunAsync(settings, cancellation);
        if (!state.Succeeded)
        {
            return Refuse(state.Errors[0].Message);
        }

        if (state.Value == DatabaseState.Foreign)
        {
            return Refuse("This database holds tables of another program or of a very old GarageBuddy. Choose another name and it will be created.");
        }

        if (state.Value == DatabaseState.GarageBuddy && await GarageInstaller.UseAsync(settings, loggers, i => i.IsInstalledAsync(cancellation)))
        {
            await data.SaveSettingsAsync(settings, CurrentAddress, cancellation);
            return Finish();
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
    public IActionResult CreateGarage() => Database is null
        ? RedirectToAction(nameof(ChooseDatabase))
        : View(new SetupGarageInput { PublicUrl = CurrentAddress });

    [HttpPost]
    public async Task<IActionResult> CreateGarage(SetupGarageInput input)
    {
        if (Database is not { } database)
        {
            return RedirectToAction(nameof(ChooseDatabase));
        }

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
                return View("Done");
            }

            await data.SaveSettingsAsync(session.Database, input.PublicUrl);
            var result = await GarageInstaller.UseAsync(database, loggers, async installer =>
            {
                await installer.MigrateAsync();
                return await installer.InstallAsync(input);
            });

            if (result.Succeeded)
            {
                return Finish();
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

    private string CurrentAddress => $"{Request.Scheme}://{Request.Host}";

    private ViewResult Finish()
    {
        session.IsCompleted = true;

        // The last page still has to load its script and styles from here.
        _ = Task.Delay(TimeSpan.FromSeconds(2)).ContinueWith(_ => lifetime.StopApplication(), TaskScheduler.Default);
        return View("Done");
    }
}
