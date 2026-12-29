using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Customers;

namespace GarageBuddy.Application.Customers.Models;

/// <summary>A customer as the form sends it.</summary>
public sealed class CustomerInput
{
    [Required]
    [StringLength(Customer.NameMaxLength, MinimumLength = Customer.NameMinLength)]
    [Display(Name = "Customer name")]
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [StringLength(Customer.AddressMaxLength)]
    public string? Address { get; set => field = value.TrimToNull(); }

    [EmailAddress]
    [StringLength(Customer.EmailMaxLength)]
    [Display(Name = "E-mail")]
    public string? Email { get; set => field = value.TrimToNull(); }

    [Phone]
    [StringLength(Customer.PhoneMaxLength)]
    public string? Phone { get; set => field = value.TrimToNull(); }

    [StringLength(Customer.CompanyNameMaxLength)]
    [Display(Name = "Company name")]
    public string? CompanyName { get; set => field = value.TrimToNull(); }

    [HttpsUrl]
    [StringLength(Customer.ImageUrlMaxLength)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set => field = value.TrimToNull(); }

    [StringLength(Customer.DescriptionMaxLength)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set => field = value.TrimToNull(); }

    [Display(Name = "User")]
    public Guid? UserId { get; set; }

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}
