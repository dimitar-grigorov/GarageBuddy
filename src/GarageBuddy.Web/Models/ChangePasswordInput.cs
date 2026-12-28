using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Models;

public sealed class ChangePasswordInput : NewPasswordInput
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;
}
