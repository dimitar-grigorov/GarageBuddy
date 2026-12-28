using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Vehicles.Catalogue;

public sealed class BrandInput : DeactivatableInput
{
    internal const int NameLength = 60;

    [Required]
    [StringLength(NameLength, MinimumLength = 2)]
    [Display(Name = "Brand name")]
    public string Name { get; set; } = string.Empty;
}
