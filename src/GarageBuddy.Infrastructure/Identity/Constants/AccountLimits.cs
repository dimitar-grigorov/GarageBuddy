namespace GarageBuddy.Infrastructure.Identity.Constants;

/// <summary>The limits of logging in, in one place, because pages, mails and messages name them too.</summary>
public static class AccountLimits
{
    public const int MinPasswordLength = 12;

    public const int MaxPasswordLength = 128;

    /// <summary>Wrong passwords before the account is locked. Many, so that a stranger cannot lock out its owner with a few tries.</summary>
    public const int MaxFailedLogins = 50;

    public const int LockoutMinutes = 10;

    /// <summary>How long the link for a new password works.</summary>
    public const int ResetLinkHours = 2;
}
