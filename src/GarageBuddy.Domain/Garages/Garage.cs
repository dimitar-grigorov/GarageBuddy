namespace GarageBuddy.Domain.Garages;

/// <summary>The details of the garage, as customers see them. One database holds one garage, so there is only one.</summary>
public sealed class Garage : Entity
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 100;
    public const int AddressMinLength = 2;
    public const int AddressMaxLength = 200;
    public const int EmailMaxLength = 150;
    public const int PhoneMaxLength = 30;
    public const int ImageUrlMaxLength = 2048;
    public const int WorkingHoursMaxLength = 100;
    public const int DescriptionMaxLength = 2000;
    public const int CoordinatesMaxLength = 40;

    public string Name { get; set; } = null!;

    public string? Address { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? ImageUrl { get; set; }

    public string? WorkingHours { get; set; }

    public string? Description { get; set; }

    public string? Coordinates { get; set; }
}
