using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Application.Common.Validation;

/// <summary>An address that starts with https://. The pages load nothing from other sites without it.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class HttpsUrlAttribute : RegularExpressionAttribute
{
    public HttpsUrlAttribute()
        : base(@"https://\S+") => ErrorMessage = "The field {0} has to start with https://.";
}
