namespace WinHello.Core.Software;

/// <summary>Result of a software management operation.</summary>
public sealed record SoftwareOperationResult(
    bool Succeeded,
    string Output,
    string Error,
    int ExitCode = 0);

/// <summary>Installed package metadata reported by winget.</summary>
public sealed record InstalledPackage(string Id, string Name, string Version, string AvailableVersion)
{
    public bool HasUpgrade =>
        !string.Equals(Version, AvailableVersion, StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(AvailableVersion);
}

/// <summary>Winget install, upgrade, export and inventory operations.</summary>
public interface ISoftwareService
{
    Task<bool> IsWingetAvailableAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InstalledPackage>> ListInstalledAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InstalledPackage>> ListUpgradesAsync(CancellationToken cancellationToken = default);

    Task<SoftwareOperationResult> InstallAsync(
        WingetPackage package,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default);

    Task<SoftwareOperationResult> UpgradeAllAsync(
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default);

    Task<SoftwareOperationResult> ExportAsync(
        string path,
        CancellationToken cancellationToken = default);
}
