namespace WinHello.Core.Security;

/// <summary>Current action of one ASR rule as reported by Defender.</summary>
public sealed record AsrRuleState(string Id, int Action);

/// <summary>Current numeric value of one Defender preference.</summary>
public sealed record DefenderPreferenceState(string Name, int Value);

/// <summary>Current numeric value (0/1) of one system-wide mitigation.</summary>
public sealed record ProcessMitigationState(string Name, int Value);

/// <summary>
/// Original security configuration captured before the first WinHello change,
/// used to restore ASR rules, Defender preferences and exploit mitigations.
/// </summary>
public sealed class SecuritySnapshot
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;

    public string? RestorePointDescription { get; init; }

    /// <summary>Rule IDs managed by WinHello at the time of the snapshot.</summary>
    public List<string> ManagedRuleIds { get; init; } = new();

    /// <summary>Every ASR rule that existed, including unrelated rules.</summary>
    public List<AsrRuleState> AsrRules { get; init; } = new();

    public List<DefenderPreferenceState> DefenderPreferences { get; init; } = new();

    public List<ProcessMitigationState> Mitigations { get; init; } = new();
}
