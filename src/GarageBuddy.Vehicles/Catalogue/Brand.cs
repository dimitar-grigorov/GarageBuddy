namespace GarageBuddy.Vehicles.Catalogue;

public sealed class Brand : DeactivatableEntity
{
    internal Brand()
    {
    }

    public string Name { get; internal set; } = null!;
}
