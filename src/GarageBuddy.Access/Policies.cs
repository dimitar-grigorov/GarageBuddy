namespace GarageBuddy.Access;

/// <summary>What pages ask for. Pages never ask for a role directly, so roles can later be composed freely.</summary>
public static class Policies
{
    public const string ManageUsers = nameof(ManageUsers);

    public const string ManageGarage = nameof(ManageGarage);

    public const string Work = nameof(Work);
}
