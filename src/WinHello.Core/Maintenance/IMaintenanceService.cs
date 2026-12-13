using WinHello.Core.Security;

namespace WinHello.Core.Maintenance;

/// <summary>Captured result of a long-running system tool.</summary>
public sealed record MaintenanceResult(
    bool Succeeded,
    int ExitCode,
    string Output,
    string Error,
    TimeSpan Duration);

/// <summary>System integrity checks and restore points.</summary>
public interface IMaintenanceService
{
    Task<MaintenanceResult> RunSfcAsync(
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default);

    Task<MaintenanceResult> RunDismAsync(
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default);

    Task<RestorePointInfo> CreateRestorePointAsync(
        string description,
        CancellationToken cancellationToken = default);

    Task<RestorePointStatus> GetRestorePointStatusAsync(
        CancellationToken cancellationToken = default);
}
