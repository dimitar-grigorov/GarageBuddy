namespace GarageBuddy.Infrastructure.Setup;

/// <summary>What the program does after <see cref="DatabaseInitializer"/>.</summary>
public enum StartupResult
{
    /// <summary>The site can open.</summary>
    Ready,

    /// <summary>There is no database or no administrator yet, so the setup opens.</summary>
    NeedsSetup,

    /// <summary>The reason is in the log. Neither the site nor the setup may open.</summary>
    Failed,
}
