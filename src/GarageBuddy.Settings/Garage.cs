namespace GarageBuddy.Settings;

/// <summary>The details of the garage, as customers see them. One database holds one garage, so there is one record.</summary>
public sealed class Garage : Entity
{
    internal Garage()
    {
    }

    public string Name { get; internal set; } = null!;

    public string? Address { get; internal set; }

    public string? Email { get; internal set; }

    public string? Phone { get; internal set; }

    public string? ImageUrl { get; internal set; }

    public string? WorkingHours { get; internal set; }

    public string? Description { get; internal set; }

    public string? Coordinates { get; internal set; }
}
