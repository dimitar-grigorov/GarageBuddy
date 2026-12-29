using GarageBuddy.Web.Areas.Admin.Controllers;
using GarageBuddy.Web.Infrastructure;
using GarageBuddy.Web.Models;
using GarageBuddy.Web.Services;
using Microsoft.AspNetCore.RateLimiting;

namespace GarageBuddy.Web.Controllers;

/// <summary>Logging in and out, a forgotten password and changing your own.</summary>
[Authorize]
public sealed class AccountController(
    AccountService accountService,
    PasswordResetMailer passwordResetMailer,
    PasswordResetWorker passwordResetWorker,
    ICurrentUser currentUser,
    IAuthorizationService authorizationService) : Controller
{
    /// <summary>The page "My account". The password is all there is on it so far.</summary>
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordInput());

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
    {
        if (!ModelState.IsValid || currentUser.Id is null)
        {
            return View(input);
        }

        var result = await accountService.ChangePasswordAsync(currentUser.Id.Value, input);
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
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginInput());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        if (await accountService.SignInAsync(input.Email, input.Password, input.RememberMe))
        {
            return RedirectToLocal(returnUrl);
        }

        ModelState.AddModelError(
            string.Empty, $"The e-mail or the password is wrong. After {AccountLimits.MaxFailedLogins} wrong tries the account is locked for {AccountLimits.LockoutMinutes} minutes.");
        return View(input);
    }

    /// <summary>Leads whoever works here to the vehicles, and a customer to the public page.</summary>
    [HttpGet]
    public async Task<IActionResult> AfterLogin()
    {
        var worksHere = await authorizationService.AuthorizeAsync(User, Policies.WorkInGarage);
        return worksHere.Succeeded
            ? RedirectToAction(nameof(VehicleController.Index), "Vehicle", new { area = "Admin" })
            : RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await accountService.SignOutAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(passwordResetMailer.CanSend ? nameof(ForgotPassword) : "ForgotPasswordUnavailable");

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public IActionResult ForgotPassword(ForgotPasswordInput input)
    {
        if (!passwordResetMailer.CanSend)
        {
            return View("ForgotPasswordUnavailable");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        passwordResetWorker.Enqueue(input.Email);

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

        var result = await accountService.ResetPasswordAsync(input.Email, input.Code, input.Password);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The password was changed. Log in with the new one.");
        return RedirectToAction(nameof(Login));
    }

    // Never to another site. A refreshed last page of the setup and "Log out" after the login has ended also ask for a login, but do not open after it.
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl)
            && !returnUrl.StartsWith("/Setup", StringComparison.OrdinalIgnoreCase)
            && !returnUrl.StartsWith("/Account/Logout", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(AfterLogin));
    }
}
