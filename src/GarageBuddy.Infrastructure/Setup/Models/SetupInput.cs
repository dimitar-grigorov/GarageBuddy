using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Garages;
using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;

namespace GarageBuddy.Infrastructure.Setup.Models;

/// <summary>What the setup needs to know, from the page in the browser or from <see cref="SetupSettings"/>.</summary>
public class SetupInput
{
    [Required]
    [StringLength(Garage.NameMaxLength, MinimumLength = Garage.NameMinLength)]
    [Display(Name = "Garage name")]
    public string GarageName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(User.EmailMaxLength)]
    [Display(Name = "Your e-mail")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [StringLength(AccountLimits.MaxPasswordLength)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Load a list of common car brands and models")]
    public bool LoadCatalogue { get; set; } = true;

    [Display(Name = "Add a few made-up customers to look around")]
    public bool LoadDemoCustomers { get; set; }
}
