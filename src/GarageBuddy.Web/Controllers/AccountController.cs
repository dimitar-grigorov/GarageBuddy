using GarageBuddy.Web.Areas.Admin.Controllers;
using GarageBuddy.Web.Infrastructure;
using GarageBuddy.Web.Models;
using GarageBuddy.Web.Services;
using Microsoft.AspNetCore.RateLimiting;

namespace GarageBuddy.Web.Controllers;

/// <summary>Logging in and out, a forgotten password and changing your own.</summary>
public sealed class AccountController(AccountService accounts) : Controller
{
    /// <summary>The page "My account". The password is all there is on it so far.</summary>
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordInput());

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput input, [FromServices] ICurrentUser user)
    {
        if (!ModelState.IsValid || user.Id is null)
        {
            return View(input);
        }

        var result = await accounts.ChangePasswordAsync(user.Id.Value, input);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The password was changed. Other devices have to log in again.");
        return RedirectToAction(nameof(ChangePassword));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? RedirectToLocal(returnUrl) : View(new LoginInput());

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        if (await accounts.SignInAsync(input.Email, input.Password, input.RememberMe))
        {
            return RedirectToLocal(returnUrl);
        }

        ModelState.AddModelError(
            string.Empty, $"The e-mail or the password is wrong. After {AccountLimits.MaxFailedLogins} wrong tries the account is locked for {AccountLimits.LockoutMinutes} minutes.");
        return View(input);
    }

    /// <summary>Leads whoever works here to the vehicles, and a customer to the public page.</summary>
    [HttpGet]
    public async Task<IActionResult> AfterLogin([FromServices] IAuthorizationService authorization)
    {
        var worksHere = await authorization.AuthorizeAsync(User, Policies.WorkInGarage);
        return worksHere.Succeeded
            ? RedirectToAction(nameof(VehicleController.Index), "Vehicle", new { area = "Admin" })
            : RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await accounts.SignOutAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword([FromServices] PasswordResetMailer mailer) => View(mailer.CanSend ? nameof(ForgotPassword) : "ForgotPasswordUnavailable");

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public IActionResult ForgotPassword(ForgotPasswordInput input, [FromServices] PasswordResetMailer mailer, [FromServices] PasswordResetWorker worker)
    {
        if (!mailer.CanSend)
        {
            return View("ForgotPasswordUnavailable");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        worker.Enqueue(input.Email);

        // The same answer for every address, so that nobody can find out who has an account.
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? code)
    {
        // Values from the link, not yet a submitted form.
        ModelState.Clear();
        return View(new ResetPasswordInput { Email = email ?? string.Empty, Code = code ?? string.Empty });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> ResetPassword(ResetPasswordInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await accounts.ResetPasswordAsync(input.Email, input.Code, input.Password);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The password was changed. Log in with the new one.");
        return RedirectToAction(nameof(Login));
    }

    // Never to another site. Also not to the setup: when its last page is refreshed, it asks for a login and is already gone.
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl) && !returnUrl.StartsWith("/Setup", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(AfterLogin));
    }
}
