namespace GarageBuddy.Domain.Vehicles;

/// <summary>Who makes the vehicle, such as Toyota.</summary>
public sealed class Brand : NamedEntity
{
    public ICollection<BrandModel> BrandModels { get; } = [];
}
