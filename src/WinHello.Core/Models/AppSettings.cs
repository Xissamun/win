namespace WinHello.Core.Models;

/// <summary>User-facing application settings persisted under <c>state/settings</c>.</summary>
public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>Selected device profile, or <see langword="null"/> while not chosen yet.</summary>
    public DeviceProfile? Profile { get; set; }

    /// <summary>Base URL of the public data contour (GitHub Pages).</summary>
    public string PublicDataBaseUrl { get; set; } = "https://xissamun.github.io/win/";

    /// <summary>Repository that hosts both public data and personal configs.</summary>
    public string RepositoryUrl { get; set; } = "https://github.com/Xissamun/win";
}
