namespace WinHello.Core.Deployment;

/// <summary>State of a managed file in either direction of synchronization.</summary>
public enum ConfigSyncStatus
{
    /// <summary>The destination does not exist yet.</summary>
    New = 0,

    /// <summary>Both sides exist and their hashes differ.</summary>
    Modified = 1,

    /// <summary>Both sides exist and their hashes match.</summary>
    Unchanged = 2,

    /// <summary>The source file referenced by the manifest is missing.</summary>
    MissingSource = 3,

    /// <summary>The destination file referenced by the manifest is missing (backup direction).</summary>
    MissingTarget = 4,

    /// <summary>The file could not be read or hashed.</summary>
    Error = 5,
}

/// <summary>One file compared by the deployment or backup planner.</summary>
public sealed record ConfigPlanItem(
    ConfigFileEntry Entry,
    string SourcePath,
    string TargetPath,
    ConfigSyncStatus Status,
    string? SourceHash,
    string? TargetHash,
    string? Error = null);

/// <summary>Dry-run view of a configuration operation.</summary>
public sealed record ConfigPlan(IReadOnlyList<ConfigPlanItem> Items, string ConfigsRoot)
{
    public int Changes => Items.Count(
        item => item.Status is ConfigSyncStatus.New or ConfigSyncStatus.Modified);

    public int Errors => Items.Count(item => item.Status == ConfigSyncStatus.Error);

    public bool HasChanges => Changes > 0;

    public bool Succeeded => Errors == 0;
}

/// <summary>Outcome for a single written or skipped file.</summary>
public sealed record ConfigApplyItem(
    ConfigFileEntry Entry,
    string TargetPath,
    ConfigSyncStatus Status,
    bool BackedUp,
    string? BackupPath,
    string? Error = null);

public sealed record ConfigApplyResult(IReadOnlyList<ConfigApplyItem> Items)
{
    public int Applied => Items.Count(item => item.Error is null && item.Status == ConfigSyncStatus.Modified);

    public int Created => Items.Count(item => item.Error is null && item.Status == ConfigSyncStatus.New);

    public int Skipped => Items.Count(item => item.Error is null && item.Status == ConfigSyncStatus.Unchanged);

    public int Failed => Items.Count(item => item.Error is not null);

    public bool Succeeded => Failed == 0;
}
