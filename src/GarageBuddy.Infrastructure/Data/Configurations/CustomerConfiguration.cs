using GarageBuddy.Domain.Customers;
using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers", Schemas.Vehicles);
        builder.Property(c => c.Name).HasMaxLength(Customer.NameMaxLength);
        builder.Property(c => c.Address).HasMaxLength(Customer.AddressMaxLength);
        builder.Property(c => c.Email).HasMaxLength(Customer.EmailMaxLength);
        builder.Property(c => c.Phone).HasMaxLength(Customer.PhoneMaxLength);
        builder.Property(c => c.CompanyName).HasMaxLength(Customer.CompanyNameMaxLength);
        builder.Property(c => c.ImageUrl).HasMaxLength(Customer.ImageUrlMaxLength);
        builder.Property(c => c.Description).HasMaxLength(Customer.DescriptionMaxLength);
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
    }
}
