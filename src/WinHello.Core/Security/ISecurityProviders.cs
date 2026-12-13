namespace WinHello.Core.Security;

/// <summary>Reads and changes Microsoft Defender configuration.</summary>
public interface IDefenderProvider
{
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    Task<bool> IsTamperProtectionEnabledAsync(CancellationToken cancellationToken = default);

    /// <returns>Every configured ASR rule, including rules not managed by WinHello.</returns>
    Task<IReadOnlyList<AsrRuleState>> GetAsrRulesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, int>> GetPreferencesAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken = default);

    Task RemoveAsrRulesAsync(
        IReadOnlyList<string> ids,
        CancellationToken cancellationToken = default);

    Task AddAsrRuleAsync(string id, int action, CancellationToken cancellationToken = default);

    Task SetPreferenceAsync(string name, int value, CancellationToken cancellationToken = default);
}

/// <summary>Reads and changes system-wide exploit protection mitigations.</summary>
public interface IProcessMitigationProvider
{
    Task<IReadOnlyDictionary<string, int>> GetSystemMitigationsAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken = default);

    Task SetSystemMitigationsAsync(
        IReadOnlyDictionary<string, int> desired,
        CancellationToken cancellationToken = default);
}

/// <summary>Checks and creates Windows restore points.</summary>
public interface IRestorePointService
{
    Task<RestorePointStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a restore point and verifies that it actually appeared.</summary>
    Task<RestorePointInfo> CreateAsync(
        string description,
        CancellationToken cancellationToken = default);
}
