namespace GarageBuddy.Domain.Common;

/// <summary>An entry of a list that the garage edits itself and chooses from by name.</summary>
public abstract class NamedEntity : DeactivatableEntity
{
    public const int NameMaxLength = 60;

    public string Name { get; set; } = null!;
}
