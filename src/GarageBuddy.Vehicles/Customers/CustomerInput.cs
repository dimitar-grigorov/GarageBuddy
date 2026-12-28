using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Vehicles.Customers;

public sealed class CustomerInput : DeactivatableInput
{
    internal const int NameLength = 150;
    internal const int AddressLength = 200;
    internal const int EmailLength = 150;
    internal const int PhoneLength = 80;
    internal const int CompanyLength = 80;
    internal const int UrlLength = 2048;
    internal const int DescriptionLength = 2000;

    [Required]
    [StringLength(NameLength, MinimumLength = 2)]
    [Display(Name = "Customer name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(AddressLength)]
    public string? Address { get; set; }

    [EmailAddress]
    [StringLength(EmailLength)]
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [Phone]
    [StringLength(PhoneLength)]
    public string? Phone { get; set; }

    [StringLength(CompanyLength)]
    [Display(Name = "Company name")]
    public string? CompanyName { get; set; }

    [RegularExpression(@"https://\S+", ErrorMessage = "The address of a picture has to start with https://.")]
    [StringLength(UrlLength)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [StringLength(DescriptionLength)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Display(Name = "User")]
    public Guid? UserId { get; set; }
}
