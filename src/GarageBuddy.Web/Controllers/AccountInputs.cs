using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Controllers;

public sealed class LoginInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me logged in")]
    public bool RememberMe { get; set; }
}

public sealed class ForgotPasswordInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;
}

public abstract class NewPasswordInput
{
    [Required]
    [StringLength(AccessLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "New password again")]
    public string PasswordAgain { get; set; } = string.Empty;
}

public sealed class ResetPasswordInput : NewPasswordInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Code { get; set; } = string.Empty;
}

public sealed class ChangePasswordInput : NewPasswordInput
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;
}
