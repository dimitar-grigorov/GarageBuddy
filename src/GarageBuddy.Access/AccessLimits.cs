namespace GarageBuddy.Access;

/// <summary>The limits of logging in, in one place, because pages, mails and messages name them too.</summary>
public static class AccessLimits
{
    public const int MinPasswordLength = 12;

    public const int MaxPasswordLength = 128;

    /// <summary>How many wrong passwords for an account one place may try before it has to wait.</summary>
    public const int MaxFailuresPerClient = 5;

    /// <summary>The same for all places together. Then the account is closed for everybody.</summary>
    public const int MaxFailuresPerAccount = 50;

    public const int LockoutMinutes = 10;

    /// <summary>How long the link for a new password works.</summary>
    public const int ResetLinkHours = 2;
}
