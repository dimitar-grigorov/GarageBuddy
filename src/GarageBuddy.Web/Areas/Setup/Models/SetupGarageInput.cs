using System.ComponentModel.DataAnnotations;
using GarageBuddy.Infrastructure.Setup.Models;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Setup.Models;

/// <summary>The third step of the setup: the garage and its first administrator, with what only the page asks.</summary>
public sealed class SetupGarageInput : SetupInput
{
    [Required]
    [RegularExpression(SiteSettings.UrlPattern, ErrorMessage = SiteSettings.UrlErrorMessage)]
    [Display(Name = "Address of this site")]
    public string PublicUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "Password again")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
