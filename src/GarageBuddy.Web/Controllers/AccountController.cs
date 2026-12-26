using Microsoft.AspNetCore.RateLimiting;

namespace GarageBuddy.Web.Controllers;

public sealed class AccountController(AccountService accounts) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new ChangePasswordInput());

    [HttpPost]
    [EnableRateLimiting(WebParts.SecretLimit)]
    public async Task<IActionResult> Index(ChangePasswordInput input, [FromServices] ICurrentUser user)
    {
        if (!ModelState.IsValid || user.Id is not { } id)
        {
            return View(input);
        }

        var result = await accounts.ChangePasswordAsync(id, input.CurrentPassword, input.Password);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(input);
        }

        this.Notify("The password was changed. Other devices have to log in again.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? Leave(returnUrl) : View(new LoginInput());

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(WebParts.SecretLimit)]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var outcome = await accounts.SignInAsync(input.Email, input.Password, input.RememberMe);
        if (outcome == SignInOutcome.Success)
        {
            return Leave(returnUrl);
        }

        ModelState.AddModelError(string.Empty, outcome == SignInOutcome.LockedOut
            ? "Too many wrong passwords. Try again in ten minutes."
            : "The e-mail or the password is wrong.");
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await accounts.SignOutAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword([FromServices] PasswordResetMail mail) => View(mail.IsPossible ? nameof(ForgotPassword) : "NoMail");

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(WebParts.SecretLimit)]
    public IActionResult ForgotPassword(ForgotPasswordInput input, [FromServices] PasswordResetMail mail)
    {
        if (!mail.IsPossible)
        {
            return View("NoMail");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        _ = mail.SendAsync(input.Email);

        // The same answer for every address, so that nobody can find out who has an account.
        return View("ResetMailSent");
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
    [EnableRateLimiting(WebParts.SecretLimit)]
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

    // Only addresses of this site, otherwise a link could lead a person from our login page to a false one.
    private RedirectResult Leave(string? returnUrl) => Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Index", "Home")!);
}
