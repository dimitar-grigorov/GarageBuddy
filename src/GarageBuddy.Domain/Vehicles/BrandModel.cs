namespace GarageBuddy.Domain.Vehicles;

/// <summary>What a brand calls one of its vehicles, such as Corolla.</summary>
public sealed class BrandModel : NamedEntity
{
    public Guid BrandId { get; set; }

    public Brand Brand { get; set; } = null!;
}
