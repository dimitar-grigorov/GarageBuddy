namespace GarageBuddy.Access;

/// <summary>What the link in a mail needs. The address is as in the account, not as someone typed it.</summary>
public sealed record PasswordReset(string Email, string Code);
