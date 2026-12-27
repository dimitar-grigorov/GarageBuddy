namespace GarageBuddy.Access;

public static class Roles
{
    public const string Administrator = "Administrator";

    public const string Manager = "Manager";

    public const string Mechanic = "Mechanic";

    /// <summary>A customer of the garage. Sees nothing of the garage's own pages.</summary>
    public const string User = "User";

    public static IReadOnlyList<string> All { get; } = [Administrator, Manager, Mechanic, User];

    /// <summary>For whoever gives the role. The rules themselves are in the policies below.</summary>
    public static string Describe(string role) => role switch
    {
        Administrator => "everything, also the users",
        Manager => "everything without the users",
        Mechanic => "vehicles, customers, brands and models",
        User => "a customer, sees only the public page",
        _ => string.Empty,
    };
}

/// <summary>What pages ask for. Pages never ask for a role directly, so roles can later be composed freely.</summary>
public static class Policies
{
    public const string ManageUsers = nameof(ManageUsers);

    public const string ManageGarage = nameof(ManageGarage);

    public const string Work = nameof(Work);
}
