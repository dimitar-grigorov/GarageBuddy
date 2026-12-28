namespace GarageBuddy.Vehicles.Catalogue;

public sealed class BrandModel : DeactivatableEntity
{
    internal BrandModel()
    {
    }

    public Guid BrandId { get; internal set; }

    public Brand Brand { get; internal set; } = null!;

    public string Name { get; internal set; } = null!;
}
