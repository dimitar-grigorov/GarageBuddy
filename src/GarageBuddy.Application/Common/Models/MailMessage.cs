namespace GarageBuddy.Application.Common.Models;

/// <summary>A mail to one person. The sender is in the settings.</summary>
public sealed record MailMessage(string To, string Subject, string Html);
