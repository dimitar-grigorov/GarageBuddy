using GarageBuddy.Infrastructure.Installation;

namespace GarageBuddy.Web.Setup;

/// <summary>For a setup without a browser: everything it would ask, given in advance.</summary>
public sealed class SetupSettings
{
    public const string Section = "Setup";

    /// <summary>Asked on the first page, at least 12 letters and digits. When empty, every start writes a new one in the log.</summary>
    public string? Code { get; set; }

    public string? AdminEmail { get; set; }

    public string? AdminPassword { get; set; }

    public string GarageName { get; set; } = "My garage";

    public bool LoadCatalogue { get; set; } = true;

    public bool LoadDemoCustomers { get; set; }

    internal InstallationInput? ToInput()
    {
        if (AdminEmail.TrimToNull() is not { } email || string.IsNullOrEmpty(AdminPassword))
        {
            return null;
        }

        return new InstallationInput
        {
            GarageName = GarageName,
            Email = email,
            Password = AdminPassword,
            LoadCatalogue = LoadCatalogue,
            LoadDemoCustomers = LoadDemoCustomers,
        };
    }
}
