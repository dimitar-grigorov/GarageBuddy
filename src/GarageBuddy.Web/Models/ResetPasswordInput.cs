using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Models;

public sealed class ResetPasswordInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [StringLength(AccountLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "New password again")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
