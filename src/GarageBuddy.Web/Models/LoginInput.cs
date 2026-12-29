using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Models;

public sealed class LoginInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me logged in")]
    public bool RememberMe { get; set; }
}
