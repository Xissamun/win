using WinHello.Core.Models;

namespace WinHello.Core.Deployment;

/// <summary>How a configuration file is written over an existing target.</summary>
public enum ConfigApplyStrategy
{
    /// <summary>Replace the target with the source file.</summary>
    Overwrite = 0,

    /// <summary>Recursively merge the source JSON object into the target JSON object.</summary>
    JsonMerge = 1,

    /// <summary>Append the source text when the target does not contain it yet.</summary>
    TextAppend = 2,
}

/// <summary>The root document stored in <c>manifest.json</c>.</summary>
public sealed class ManifestDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<ConfigFileEntry> Files { get; init; } = Array.Empty<ConfigFileEntry>();

    /// <summary>Returns the entries that apply to the selected device profile.</summary>
    public IEnumerable<ConfigFileEntry> ForProfile(DeviceProfile profile) =>
        Files.Where(entry => AppliesTo(entry, profile));

    public static bool AppliesTo(ConfigFileEntry entry, DeviceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Tags.Count == 0)
        {
            return true;
        }

        return entry.Tags.Contains(DeviceProfile.Common) || entry.Tags.Contains(profile);
    }
}

/// <summary>A single managed configuration file.</summary>
public sealed class ConfigFileEntry
{
    public required string Id { get; init; }

    /// <summary>Path relative to the configs directory.</summary>
    public required string Source { get; init; }

    /// <summary>Absolute path that may contain <c>%APPDATA%</c> style variables.</summary>
    public required string Target { get; init; }

    /// <summary>Process names to close before the file is written.</summary>
    public IReadOnlyList<string> Processes { get; init; } = Array.Empty<string>();

    public ConfigApplyStrategy Strategy { get; init; } = ConfigApplyStrategy.Overwrite;

    /// <summary>Profiles the entry applies to. Empty means every profile.</summary>
    public IReadOnlyList<DeviceProfile> Tags { get; init; } = Array.Empty<DeviceProfile>();
}
