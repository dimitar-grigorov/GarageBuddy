using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles.Catalogue;

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands", VehiclesModule.Schema);
        builder.Property(b => b.Name).HasMaxLength(BrandInput.NameLength);
        builder.HasIndex(b => b.Name).IsUnique();
    }
}
