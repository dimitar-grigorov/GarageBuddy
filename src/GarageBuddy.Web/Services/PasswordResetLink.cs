namespace GarageBuddy.Web.Services;

/// <summary>Where a new password is chosen, and the e-mail of the account it is for.</summary>
public sealed record PasswordResetLink(string Email, string Url);
