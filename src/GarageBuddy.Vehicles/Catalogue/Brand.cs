using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles;

public sealed class Brand : DeactivatableEntity
{
    internal Brand()
    {
    }

    public string Name { get; internal set; } = null!;
}

public sealed class BrandInput : DeactivatableInput
{
    internal const int NameLength = 60;

    [Required]
    [StringLength(NameLength, MinimumLength = 2)]
    [Display(Name = "Brand Name")]
    public string Name { get; set; } = string.Empty;
}

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands", VehiclesModule.Schema);
        builder.Property(b => b.Name).HasMaxLength(BrandInput.NameLength);
        builder.HasIndex(b => b.Name).IsUnique();
    }
}
