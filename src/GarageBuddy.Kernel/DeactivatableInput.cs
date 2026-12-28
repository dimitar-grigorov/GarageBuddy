using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Kernel;

/// <summary>The same for a record that can be deactivated.</summary>
public abstract class DeactivatableInput : RecordInput
{
    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }
}
