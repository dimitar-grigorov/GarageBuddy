using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Models;

public sealed class ForgotPasswordInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
