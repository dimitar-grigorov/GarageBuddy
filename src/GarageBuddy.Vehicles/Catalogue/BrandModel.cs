using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles;

public sealed class BrandModel : DeactivatableEntity
{
    internal BrandModel()
    {
    }

    public Guid BrandId { get; internal set; }

    public Brand Brand { get; internal set; } = null!;

    public string Name { get; internal set; } = null!;
}

public sealed class BrandModelInput : DeactivatableInput
{
    internal const int NameLength = 50;

    [Required]
    [StringLength(NameLength)]
    [Display(Name = "Model Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Brand")]
    public Guid? BrandId { get; set; }
}

internal sealed class BrandModelConfiguration : IEntityTypeConfiguration<BrandModel>
{
    public void Configure(EntityTypeBuilder<BrandModel> builder)
    {
        builder.ToTable("BrandModels", VehiclesModule.Schema);
        builder.Property(m => m.Name).HasMaxLength(BrandModelInput.NameLength);
        builder.HasIndex(m => new { m.BrandId, m.Name }).IsUnique();
    }
}
