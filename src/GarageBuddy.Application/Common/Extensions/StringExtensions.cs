namespace GarageBuddy.Application.Common.Extensions;

public static class StringExtensions
{
    /// <summary>Without surrounding spaces, and null instead of an empty text.</summary>
    public static string? TrimToNull(this string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
