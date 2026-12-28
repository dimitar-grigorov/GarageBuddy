using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Vehicles.Catalogue;

public sealed class BrandModelInput : DeactivatableInput
{
    internal const int NameLength = 50;

    [Required]
    [StringLength(NameLength)]
    [Display(Name = "Model name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Brand")]
    public Guid? BrandId { get; set; }
}
