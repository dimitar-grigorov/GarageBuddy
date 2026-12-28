using System.ComponentModel.DataAnnotations;
using GarageBuddy.Infrastructure.Installation;
using GarageBuddy.Web.Hosting;

namespace GarageBuddy.Web.Setup;

public sealed class SetupGarageInput : InstallationInput
{
    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "Password again")]
    public string PasswordAgain { get; set; } = string.Empty;

    [Required]
    [RegularExpression(SiteSettings.UrlRule, ErrorMessage = SiteSettings.UrlExample)]
    [Display(Name = "Address of this site")]
    public string PublicUrl { get; set; } = string.Empty;
}
