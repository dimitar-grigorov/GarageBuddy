using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Garages;

namespace GarageBuddy.Application.Garages.Models;

/// <summary>The details of the garage as the form sends them.</summary>
public sealed class GarageInput
{
    [Required]
    [StringLength(Garage.NameMaxLength, MinimumLength = Garage.NameMinLength)]
    [Display(Name = "Garage name")]
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [StringLength(Garage.AddressMaxLength, MinimumLength = Garage.AddressMinLength)]
    public string? Address { get; set => field = value.TrimToNull(); }

    [EmailAddress]
    [StringLength(Garage.EmailMaxLength)]
    [Display(Name = "E-mail")]
    public string? Email { get; set => field = value.TrimToNull(); }

    [Phone]
    [StringLength(Garage.PhoneMaxLength)]
    public string? Phone { get; set => field = value.TrimToNull(); }

    [HttpsUrl]
    [StringLength(Garage.ImageUrlMaxLength)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set => field = value.TrimToNull(); }

    [StringLength(Garage.WorkingHoursMaxLength)]
    [Display(Name = "Working hours")]
    public string? WorkingHours { get; set => field = value.TrimToNull(); }

    [StringLength(Garage.DescriptionMaxLength)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set => field = value.TrimToNull(); }

    // Latitude from -90 to 90, a comma, longitude from -180 to 180. The browser checks before the setter trims, so spaces around them are allowed here.
    [StringLength(Garage.CoordinatesMaxLength)]
    [RegularExpression(@"\s*[-+]?([1-8]?\d(\.\d+)?|90(\.0+)?),\s*[-+]?(180(\.0+)?|((1[0-7]\d)|([1-9]?\d))(\.\d+)?)\s*", ErrorMessage = "Invalid coordinates.")]
    [Display(Name = "Location (coordinates)")]
    public string? Coordinates { get; set => field = value.TrimToNull(); }

    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}
