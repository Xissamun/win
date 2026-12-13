using WinHello.Core.Models;

namespace WinHello.Core.Deployment;

/// <summary>Expands environment variables and joins paths for the current user.</summary>
public interface IPathResolver
{
    string Expand(string path);

    string Combine(string left, string right);
}

/// <summary>Computes content hashes used to compare managed files.</summary>
public interface IFileHasher
{
    /// <summary>Returns the lowercase SHA256 hex string, or <see langword="null"/> when the file is absent.</summary>
    Task<string?> TryComputeHashAsync(string path, CancellationToken cancellationToken = default);
}

/// <summary>Finds and closes processes that lock managed configuration files.</summary>
public interface IProcessController
{
    IReadOnlyList<string> FindRunning(IReadOnlyList<string> processNames);

    int Close(IReadOnlyList<string> processNames);
}

/// <summary>Plan and apply configuration files from the repository into the system.</summary>
public interface IConfigDeploymentService
{
    Task<ConfigPlan> PlanAsync(
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile,
        CancellationToken cancellationToken = default);

    Task<ConfigApplyResult> ApplyAsync(
        ConfigPlan plan,
        CancellationToken cancellationToken = default);
}

/// <summary>Copy changed system files back into the repository and optionally push them.</summary>
public interface IConfigBackupService
{
    Task<ConfigPlan> PlanAsync(
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile,
        CancellationToken cancellationToken = default);

    Task<ConfigApplyResult> BackupAsync(
        ConfigPlan plan,
        CancellationToken cancellationToken = default);
}
