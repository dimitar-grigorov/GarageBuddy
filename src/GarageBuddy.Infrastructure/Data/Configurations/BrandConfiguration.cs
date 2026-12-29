using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.Property(b => b.Name).HasMaxLength(Brand.NameMaxLength);
        builder.HasIndex(b => b.Name).IsUnique();
        builder.HasMany(b => b.BrandModels).WithOne(m => m.Brand).HasForeignKey(m => m.BrandId);
    }
}
