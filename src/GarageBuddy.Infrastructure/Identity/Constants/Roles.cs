namespace GarageBuddy.Infrastructure.Identity.Constants;

/// <summary>The names of the roles. DependencyInjection.cs says which <see cref="Policies"/> each of them meets.</summary>
public static class Roles
{
    public const string Administrator = "Administrator";

    public const string Manager = "Manager";

    public const string Mechanic = "Mechanic";

    /// <summary>Whose vehicles come to the garage. Sees nothing of the garage's own pages.</summary>
    public const string Customer = "Customer";

    public static IReadOnlyList<string> All { get; } = [Administrator, Manager, Mechanic, Customer];
}
