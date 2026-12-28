using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Models;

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
