namespace GarageBuddy.Vehicles.Catalogue;

/// <summary>One entry of a short list that the garage edits itself: fuels, gearboxes, drives.</summary>
public abstract class VehicleType : DeactivatableEntity
{
    public string Name { get; internal set; } = null!;
}
