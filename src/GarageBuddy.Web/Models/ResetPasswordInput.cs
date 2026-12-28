using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Models;

public sealed class ResetPasswordInput : NewPasswordInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Code { get; set; } = string.Empty;
}
