namespace GarageBuddy.Infrastructure.Identity.Constants;

/// <summary>Authorization policies. Pages require a policy, never a role.</summary>
public static class Policies
{
    public const string ManageUsers = nameof(ManageUsers);

    public const string ManageGarage = nameof(ManageGarage);

    public const string WorkInGarage = nameof(WorkInGarage);
}
