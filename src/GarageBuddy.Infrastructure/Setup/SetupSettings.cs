using GarageBuddy.Infrastructure.Setup.Models;

namespace GarageBuddy.Infrastructure.Setup;

/// <summary>For a setup without a browser: everything it would ask, given in advance.</summary>
public sealed class SetupSettings
{
    public const string SectionName = "Setup";

    /// <summary>Asked on the first page, at least 12 letters and digits. When empty, every start writes a new one in the log.</summary>
    public string? Code { get; set; }

    public string? AdminEmail { get; set; }

    public string? AdminPassword { get; set; }

    public string GarageName { get; set; } = "My garage";

    public bool LoadCatalogue { get; set; } = true;

    public bool LoadDemoCustomers { get; set; }

    /// <summary>Null when nobody has given an administrator, so the setup has to ask in the browser.</summary>
    internal SetupInput? ToInput()
    {
        if (AdminEmail.TrimToNull() is not { } email || string.IsNullOrEmpty(AdminPassword))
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
