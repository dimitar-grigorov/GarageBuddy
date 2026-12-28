using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Vehicles.Catalogue;

public sealed class VehicleTypeInput : DeactivatableInput
{
    internal const int NameLength = 50;

    [Required]
    [StringLength(NameLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
