namespace WinHello.Core.Software;

/// <summary>The root document stored in <c>winget.json</c>.</summary>
public sealed class WingetDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<WingetPackage> Packages { get; init; } = Array.Empty<WingetPackage>();

    public IEnumerable<WingetPackage> ForProfile(Models.DeviceProfile profile) =>
        Packages.Where(package => AppliesTo(package.Tags, profile));

    internal static bool AppliesTo(IReadOnlyList<Models.DeviceProfile> tags, Models.DeviceProfile profile)
    {
        if (tags.Count == 0)
        {
            return true;
        }

        return tags.Contains(Models.DeviceProfile.Common) || tags.Contains(profile);
    }
}

/// <summary>A package installed through winget.</summary>
public sealed class WingetPackage
{
    public required string Id { get; init; }

    public string? Name { get; init; }

    /// <summary>Stable category key, for example <c>development</c> or <c>gaming</c>.</summary>
    public string? Category { get; init; }

    public string Source { get; init; } = "winget";

    public string? Scope { get; init; }

    public bool Optional { get; init; }

    public IReadOnlyList<Models.DeviceProfile> Tags { get; init; } = Array.Empty<Models.DeviceProfile>();
}

/// <summary>The root document stored in <c>github.json</c>.</summary>
public sealed class GithubDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<GithubPackage> Packages { get; init; } = Array.Empty<GithubPackage>();

    public IEnumerable<GithubPackage> ForProfile(Models.DeviceProfile profile) =>
        Packages.Where(package => WingetDocument.AppliesTo(package.Tags, profile));
}

public enum GithubInstaller
{
    Msi = 0,
    Nsis = 1,
    Inno = 2,
    PortableZip = 3,
    Exe = 4,
}

/// <summary>A program downloaded from the latest GitHub release.</summary>
public sealed class GithubPackage
{
    public required string Id { get; init; }

    public string? Name { get; init; }

    /// <summary>Stable category key used by the UI grouping.</summary>
    public string? Category { get; init; }

    /// <summary>Repository in <c>owner/name</c> form.</summary>
    public required string Repo { get; init; }

    /// <summary>Regular expression matched against release asset names.</summary>
    public required string AssetPattern { get; init; }

    public GithubInstaller Installer { get; init; } = GithubInstaller.Exe;

    public IReadOnlyList<string> InstallArgs { get; init; } = Array.Empty<string>();

    public string? PortablePath { get; init; }

    public string? Sha256 { get; init; }

    public IReadOnlyList<Models.DeviceProfile> Tags { get; init; } = Array.Empty<Models.DeviceProfile>();
}

/// <summary>The root document stored in <c>manual.json</c>.</summary>
public sealed class ManualDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<ManualItem> Items { get; init; } = Array.Empty<ManualItem>();

    public IEnumerable<ManualItem> ForProfile(Models.DeviceProfile profile) =>
        Items.Where(item => WingetDocument.AppliesTo(item.Tags, profile));
}

/// <summary>A card for software installed manually from the vendor site.</summary>
public sealed class ManualItem
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Stable category key used by the UI grouping.</summary>
    public string? Category { get; init; }

    public required string Url { get; init; }

    public string? DownloadUrl { get; init; }

    public string? Notes { get; init; }

    public ManualDetect? Detect { get; init; }

    public IReadOnlyList<Models.DeviceProfile> Tags { get; init; } = Array.Empty<Models.DeviceProfile>();
}

public sealed class ManualDetect
{
    public string? WingetId { get; init; }

    public string? Path { get; init; }

    public string? Registry { get; init; }
}
