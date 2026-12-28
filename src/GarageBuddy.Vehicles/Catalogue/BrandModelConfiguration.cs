using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles.Catalogue;

internal sealed class BrandModelConfiguration : IEntityTypeConfiguration<BrandModel>
{
    public void Configure(EntityTypeBuilder<BrandModel> builder)
    {
        builder.ToTable("BrandModels", VehiclesModule.Schema);
        builder.Property(m => m.Name).HasMaxLength(BrandModelInput.NameLength);
        builder.HasIndex(m => new { m.BrandId, m.Name }).IsUnique();
    }
}
