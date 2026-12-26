namespace GarageBuddy.Web;

/// <summary>For a setup without a browser: everything it would ask, given in advance.</summary>
public sealed class SetupSettings
{
    public const string Section = "Setup";

    /// <summary>The code asked on the first page, at least 12 letters and digits. When it is empty, a new one is written in the log on every start.</summary>
    public string? Code { get; set; }

    public string? AdminEmail { get; set; }

    public string? AdminPassword { get; set; }

    public string GarageName { get; set; } = "My garage";

    public bool LoadCatalogue { get; set; } = true;

    public bool LoadDemoCustomers { get; set; }

    internal InstallationInput? ToInput() => AdminEmail.Clean() is not { } email || string.IsNullOrEmpty(AdminPassword) ? null : new InstallationInput
    {
        GarageName = GarageName,
        Email = email,
        Password = AdminPassword,
        LoadCatalogue = LoadCatalogue,
        LoadDemoCustomers = LoadDemoCustomers,
    };
}
