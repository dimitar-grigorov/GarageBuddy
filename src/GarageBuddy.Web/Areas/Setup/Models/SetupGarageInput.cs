using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Garages;
using GarageBuddy.Infrastructure.Identity.Entities;
using GarageBuddy.Infrastructure.Setup.Models;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Setup.Models;

/// <summary>The third step of the setup: the garage and its first administrator.</summary>
public sealed class SetupGarageInput
{
    [Required]
    [StringLength(Garage.NameMaxLength, MinimumLength = Garage.NameMinLength)]
    [Display(Name = "Garage name")]
    public string GarageName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [RegularExpression(SiteSettings.UrlPattern, ErrorMessage = SiteSettings.UrlErrorMessage)]
    [Display(Name = "Address of this site")]
    public string PublicUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(User.EmailMaxLength)]
    [Display(Name = "Your e-mail")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [StringLength(AccountLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "Password again")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "Load a list of common car brands and models")]
    public bool LoadCatalogue { get; set; } = true;

    [Display(Name = "Add a few made-up customers to look around")]
    public bool LoadDemoCustomers { get; set; }

    public SetupInput ToSetupInput()
    {
        return new()
        {
            GarageName = GarageName,
            Email = Email,
            Password = Password,
            LoadCatalogue = LoadCatalogue,
            LoadDemoCustomers = LoadDemoCustomers,
        };
    }
}
