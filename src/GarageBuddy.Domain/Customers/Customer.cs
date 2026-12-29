namespace GarageBuddy.Domain.Customers;

/// <summary>A person or a company whose vehicles come to the garage.</summary>
public sealed class Customer : DeactivatableEntity
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 150;
    public const int AddressMaxLength = 200;
    public const int EmailMaxLength = 256;
    public const int PhoneMaxLength = 50;
    public const int CompanyNameMaxLength = 80;
    public const int ImageUrlMaxLength = 2048;
    public const int DescriptionMaxLength = 2000;

    public string Name { get; set; } = null!;

    public string? Address { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? CompanyName { get; set; }

    public string? ImageUrl { get; set; }

    public string? Description { get; set; }

    /// <summary>The account with which the customer signs in, if there is one.</summary>
    public Guid? UserId { get; set; }
}
