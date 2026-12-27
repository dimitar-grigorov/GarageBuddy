using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Settings;

public sealed class GarageInput : RecordInput
{
    /// <summary>Public, because the setup asks for the name before there is a garage.</summary>
    public const int NameLength = 100;
    public const int NameMinLength = 2;

    internal const int AddressLength = 200;
    internal const int EmailLength = 150;
    internal const int PhoneLength = 30;
    internal const int UrlLength = 2048;
    internal const int WorkingHoursLength = 100;
    internal const int DescriptionLength = 2000;
    internal const int CoordinatesLength = 40;

    [Required]
    [StringLength(NameLength, MinimumLength = NameMinLength)]
    [Display(Name = "Garage name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(AddressLength, MinimumLength = 2)]
    public string? Address { get; set; }

    [EmailAddress]
    [StringLength(EmailLength)]
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [Phone]
    [StringLength(PhoneLength)]
    public string? Phone { get; set; }

    [RegularExpression(@"https://\S+", ErrorMessage = "The address of a picture has to start with https://.")]
    [StringLength(UrlLength)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [StringLength(WorkingHoursLength)]
    [Display(Name = "Working hours")]
    public string? WorkingHours { get; set; }

    [StringLength(DescriptionLength)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [StringLength(CoordinatesLength)]
    [RegularExpression(@"^\s*[-+]?([1-8]?\d(\.\d+)?|90(\.0+)?),\s*[-+]?(180(\.0+)?|((1[0-7]\d)|([1-9]?\d))(\.\d+)?)\s*$", ErrorMessage = "Invalid coordinates.")]
    [Display(Name = "Location (coordinates)")]
    public string? Coordinates { get; set; }
}
