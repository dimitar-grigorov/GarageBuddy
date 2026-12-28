namespace GarageBuddy.Kernel;

public sealed record MailMessage(string To, string Subject, string Html);
