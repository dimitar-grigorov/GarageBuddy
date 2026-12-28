namespace GarageBuddy.Vehicles.Customers;

/// <summary>A person or a company whose vehicles come to the garage.</summary>
public sealed class Customer : DeactivatableEntity
{
    internal Customer()
    {
    }

    public string Name { get; internal set; } = null!;

    public string? Address { get; internal set; }

    public string? Email { get; internal set; }

    public string? Phone { get; internal set; }

    public string? CompanyName { get; internal set; }

    public string? ImageUrl { get; internal set; }

    public string? Description { get; internal set; }

    /// <summary>The account with which the customer signs in, if there is one.</summary>
    public Guid? UserId { get; internal set; }
}
