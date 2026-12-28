using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles.Customers;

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
