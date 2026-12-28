using System.ComponentModel.DataAnnotations;
using GarageBuddy.Access;
using GarageBuddy.Settings;

namespace GarageBuddy.Infrastructure.Installation;

/// <summary>What a new garage needs to know.</summary>
public class InstallationInput
{
    [Required]
    [StringLength(GarageInput.NameLength, MinimumLength = GarageInput.NameMinLength)]
    [Display(Name = "Garage name")]
    public string GarageName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Your e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(AccessLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Load a list of common car brands and models")]
    public bool LoadCatalogue { get; set; } = true;

    [Display(Name = "Add a few made-up customers to look around")]
    public bool LoadDemoCustomers { get; set; }
}
