using System.ComponentModel.DataAnnotations;
using GarageBuddy.Infrastructure.Identity.Constants;

namespace GarageBuddy.Infrastructure.Identity.Models;

/// <summary>What a person fills in to change their own password.</summary>
public sealed class ChangePasswordInput
{
    [Required]
    [StringLength(AccountLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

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
