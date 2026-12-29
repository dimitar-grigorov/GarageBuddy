using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands", Schemas.Vehicles);
        builder.Property(b => b.Name).HasMaxLength(Brand.NameMaxLength);
        builder.HasIndex(b => b.Name).IsUnique();
    }
}
