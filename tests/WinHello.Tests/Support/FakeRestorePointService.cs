using WinHello.Core.Security;

namespace WinHello.Tests.Support;

/// <summary>Configurable restore point fake.</summary>
internal sealed class FakeRestorePointService : IRestorePointService
{
    public bool CanCreate { get; set; } = true;

    public string? Error { get; set; } = "System Restore отключён.";

    public int CreateCalls { get; private set; }

    public bool Available { get; set; } = true;

    public Task<RestorePointStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Available
            ? new RestorePointStatus(true, 1, "2026-01-01T00:00:00", null)
            : new RestorePointStatus(false, 0, null, Error));

    public Task<RestorePointInfo> CreateAsync(
        string description,
        CancellationToken cancellationToken = default)
    {
        CreateCalls++;
        return Task.FromResult(CanCreate
            ? new RestorePointInfo(true, description, null)
            : new RestorePointInfo(false, description, Error));
    }
}
