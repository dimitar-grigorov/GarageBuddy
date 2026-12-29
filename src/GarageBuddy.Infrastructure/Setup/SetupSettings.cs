using GarageBuddy.Infrastructure.Setup.Models;

namespace GarageBuddy.Infrastructure.Setup;

/// <summary>For a setup without a browser: everything it would ask, given in advance.</summary>
public sealed class SetupSettings
{
    public const string SectionName = "Setup";

    public string? AdminEmail { get; set => field = value.TrimToNull(); }

    public string? AdminPassword { get; set; }

    public string GarageName { get; set; } = "My garage";

    public bool LoadCatalogue { get; set; } = true;

    public bool LoadDemoCustomers { get; set; }

    /// <summary>Null when nobody has given an administrator, so the setup has to ask in the browser.</summary>
    internal SetupInput? ToInput()
    {
        if (AdminEmail is not { } email || string.IsNullOrEmpty(AdminPassword))
        {
            return null;
        }

        return new SetupInput
        {
            GarageName = GarageName,
            Email = email,
            Password = AdminPassword,
            LoadCatalogue = LoadCatalogue,
            LoadDemoCustomers = LoadDemoCustomers,
        };
    }
}
