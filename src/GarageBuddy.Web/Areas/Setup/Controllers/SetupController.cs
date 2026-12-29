using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Files;
using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Web.Areas.Setup.Models;
using GarageBuddy.Web.Areas.Setup.Services;
using GarageBuddy.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Areas.Setup.Controllers;

/// <summary>Three steps: the code from the log, the database, the garage with its first administrator.</summary>
[Area("Setup")]
public sealed partial class SetupController(
    SetupState state,
    DataFolder dataFolder,
    SettingsFileWriter settingsFileWriter,
    DatabaseSetupService databaseSetupService,
    IOptions<DatabaseSettings> configuredDatabase,
    IOptions<SiteSettings> site,
    IHostApplicationLifetime lifetime,
    ILogger<SetupController> logger) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (state.IsCompleted)
        {
            context.Result = Done();
            return;
        }

        var needsCode = context.ActionDescriptor.RouteValues["action"] is not (nameof(Index) or nameof(Code));
        if (needsCode && !state.IsUnlockedFor(HttpContext))
        {
            context.Result = RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public IActionResult Index() => state.IsUnlockedFor(HttpContext) ? RedirectToNextStep() : View("Code");

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public IActionResult Code(string? code)
    {
        if (state.TryUnlock(code, HttpContext))
        {
            return RedirectToNextStep();
        }

        ModelState.AddModelError(string.Empty, "This is not the code. It changes every time the program starts, so look at the end of the log.");
        return View("Code");
    }

    [HttpGet]
    public IActionResult ChooseDatabase() =>
        configuredDatabase.Value.IsConfigured ? RedirectToAction(nameof(CreateGarage)) : View(new SetupDatabaseInput());

    [HttpPost]
    public async Task<IActionResult> ChooseDatabase(SetupDatabaseInput input, CancellationToken cancellationToken)
    {
        if (configuredDatabase.Value.IsConfigured)
        {
            return RedirectToAction(nameof(CreateGarage));
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var database = input.ToSettings();
        var probed = await DatabaseProbe.ProbeAsync(database, cancellationToken);
        var problem = probed.Succeeded ? DatabaseProbe.GetUnusableReason(probed.Value) : probed.Errors[0].Message;
        if (problem is not null)
        {
            ModelState.AddModelError(string.Empty, problem);
            return View(input);
        }

        try
        {
            // A garage whose settings were lost. It has an administrator, so nobody may become another one.
            if (probed.Value == DatabaseState.Compatible && await DatabaseSetupService.IsCompletedAsync(database, cancellationToken))
            {
                settingsFileWriter.Save(database, PublicUrl);
                return Finish(PublicUrl);
            }
        }
        catch (Exception exception) when (Describe(exception) is { } reason)
        {
            LogFailed(exception);
            ModelState.AddModelError(string.Empty, reason);
            return View(input);
        }

        state.EnteredDatabase = database;
        return RedirectToAction(nameof(CreateGarage));
    }

    [HttpGet]
    public IActionResult CreateGarage()
    {
        return Database is null
            ? RedirectToAction(nameof(ChooseDatabase))
            : View(new SetupGarageInput { PublicUrl = PublicUrl });
    }

    /// <summary>Without a cancellation token: what has begun is finished even if the browser goes away.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateGarage(SetupGarageInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        await state.CreationLock.WaitAsync();
        try
        {
            if (state.IsCompleted)
            {
                return Done();
            }

            // Read once, because another window could enter a different one in the meantime.
            if (Database is not { } database)
            {
                return RedirectToAction(nameof(ChooseDatabase));
            }

            settingsFileWriter.Save(configuredDatabase.Value.IsConfigured ? null : database, input.PublicUrl);
            var result = await databaseSetupService.RunAsync(database, input);
            if (result.Succeeded)
            {
                return Finish(input.PublicUrl);
            }

            this.AddErrors(result);
        }
        catch (Exception exception) when (Describe(exception) is { } reason)
        {
            LogFailed(exception);
            ModelState.AddModelError(string.Empty, reason);
        }
        finally
        {
            state.CreationLock.Release();
        }

        return View(input);
    }

    private DatabaseSettings? Database => configuredDatabase.Value.IsConfigured ? configuredDatabase.Value : state.EnteredDatabase;

    // The address in the settings was put there on purpose. The one in the browser may be only a way to the server.
    private string PublicUrl => site.Value.PublicUrl ?? CurrentUrl;

    private string CurrentUrl => $"{Request.Scheme}://{Request.Host}";

    /// <summary>Null for an error that the person in front of the setup cannot do anything about.</summary>
    private string? Describe(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException
            ? $"The settings cannot be written in {dataFolder.SettingsFile}. Allow the program to write there."
            : DatabaseErrors.Describe(exception);
    }

    private RedirectToActionResult RedirectToNextStep() => RedirectToAction(Database is null ? nameof(ChooseDatabase) : nameof(CreateGarage));

    private ViewResult Finish(string publicUrl)
    {
        state.SiteUrl = publicUrl.TrimEnd('/');
        _ = StopSoonAsync();
        return Done();
    }

    private ViewResult Done()
    {
        var isHere = string.Equals(state.SiteUrl, CurrentUrl, StringComparison.OrdinalIgnoreCase);
        return View("Done", new SetupDoneViewModel(state.SiteUrl!, isHere));
    }

    // Not at once, because the last page still has to load its script and styles from here.
    private async Task StopSoonAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(2));
        lifetime.StopApplication();
    }

    [LoggerMessage(LogLevel.Error, "The garage was not set up.")]
    private partial void LogFailed(Exception exception);
}
