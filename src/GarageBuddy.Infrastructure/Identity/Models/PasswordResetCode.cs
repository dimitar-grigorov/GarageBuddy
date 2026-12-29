namespace GarageBuddy.Infrastructure.Identity.Models;

/// <summary>The code for a password reset link. Email is the stored address, not the typed one.</summary>
public sealed record PasswordResetCode(string Email, string Code);
