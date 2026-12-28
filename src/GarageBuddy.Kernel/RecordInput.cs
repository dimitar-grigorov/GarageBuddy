namespace GarageBuddy.Kernel;

/// <summary>What a form or an API client sends to create or change a record.</summary>
public abstract class RecordInput
{
    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}
