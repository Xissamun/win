using WinHello.Core.Abstractions;
using WinHello.Core.Maintenance;
using WinHello.Core.Security;

namespace WinHello.Infrastructure.Maintenance;

/// <summary>SFC, DISM and restore points for the maintenance page.</summary>
public sealed class MaintenanceService : IMaintenanceService
{
    private readonly IProcessRunner _runner;
    private readonly IRestorePointService _restorePoints;

    public MaintenanceService(IProcessRunner runner, IRestorePointService restorePoints)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _restorePoints = restorePoints ?? throw new ArgumentNullException(nameof(restorePoints));
    }

    public Task<MaintenanceResult> RunSfcAsync(
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default) =>
        RunAsync(
            Environment.SystemDirectory + @"\sfc.exe",
            new[] { "/scannow" },
            onOutput,
            TimeSpan.FromMinutes(90),
            cancellationToken);

    public Task<MaintenanceResult> RunDismAsync(
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default) =>
        RunAsync(
            Environment.SystemDirectory + @"\dism.exe",
            new[] { "/Online", "/Cleanup-Image", "/RestoreHealth" },
            onOutput,
            TimeSpan.FromMinutes(120),
            cancellationToken);

    public Task<RestorePointInfo> CreateRestorePointAsync(
        string description,
        CancellationToken cancellationToken = default) =>
        _restorePoints.CreateAsync(description, cancellationToken);

    public Task<RestorePointStatus> GetRestorePointStatusAsync(
        CancellationToken cancellationToken = default) =>
        _restorePoints.GetStatusAsync(cancellationToken);

    private async Task<MaintenanceResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Action<string>? onOutput,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _runner.RunAsync(
                new ProcessRequest
                {
                    FileName = fileName,
                    Arguments = arguments,
                    OnStandardOutput = onOutput,
                    OnStandardError = onOutput,
                    Timeout = timeout,
                },
                cancellationToken).ConfigureAwait(false);

            return new MaintenanceResult(
                result.Succeeded,
                result.ExitCode,
                result.StandardOutput.Trim(),
                result.StandardError.Trim(),
                result.Duration);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or TimeoutException)
        {
            return new MaintenanceResult(
                false,
                -1,
                string.Empty,
                ex.Message,
                TimeSpan.Zero);
        }
    }
}
