using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles;

/// <summary>A person or a company whose vehicles come to the garage.</summary>
public sealed class Customer : DeactivatableEntity
{
    internal Customer()
    {
    }

    public string Name { get; internal set; } = null!;

    public string? Address { get; internal set; }

    public string? Email { get; internal set; }

    public string? Phone { get; internal set; }

    public string? CompanyName { get; internal set; }

    public string? ImageUrl { get; internal set; }

    public string? Description { get; internal set; }

    /// <summary>The account with which the customer signs in, if there is one.</summary>
    public Guid? UserId { get; internal set; }
}

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers", VehiclesModule.Schema);
        builder.Property(c => c.Name).HasMaxLength(CustomerInput.NameLength);
        builder.Property(c => c.Address).HasMaxLength(CustomerInput.AddressLength);
        builder.Property(c => c.Email).HasMaxLength(CustomerInput.EmailLength);
        builder.Property(c => c.Phone).HasMaxLength(CustomerInput.PhoneLength);
        builder.Property(c => c.CompanyName).HasMaxLength(CustomerInput.CompanyLength);
        builder.Property(c => c.ImageUrl).HasMaxLength(CustomerInput.UrlLength);
        builder.Property(c => c.Description).HasMaxLength(CustomerInput.DescriptionLength);
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
    }
}
