namespace WinHello.Core.Security;

/// <summary>Availability of System Restore.</summary>
public sealed record RestorePointStatus(
    bool Available,
    int Count,
    string? LastCreationTime,
    string? Error)
{
    public static RestorePointStatus Unavailable(string? error) => new(false, 0, null, error);
}

/// <summary>Result of an attempt to create a restore point.</summary>
public sealed record RestorePointInfo(bool Created, string? Description, string? Error);

/// <summary>One planned security change.</summary>
public sealed record SecurityPlanItem(
    SecurityArea Area,
    string Subject,
    string Current,
    string Desired,
    bool NeedsChange,
    string? Error = null);

/// <summary>Full dry-run view of the security configuration.</summary>
public sealed record SecurityPlan(
    IReadOnlyList<SecurityPlanItem> Items,
    RestorePointStatus RestorePoint,
    bool TamperProtectionEnabled,
    bool DefenderAvailable,
    IReadOnlyList<string> ValidationErrors)
{
    public bool HasChanges => Items.Any(item => item.NeedsChange && item.Error is null);

    public bool CanApply =>
        DefenderAvailable && ValidationErrors.Count == 0 && RestorePoint.Available;
}

/// <summary>A failure recorded while applying or reverting security settings.</summary>
public sealed record SecurityIssue(SecurityArea Area, string Subject, string Message);

public sealed record SecurityApplyResult(
    bool Succeeded,
    bool RestorePointCreated,
    int AsrApplied,
    int DefenderApplied,
    int MitigationsApplied,
    IReadOnlyList<SecurityIssue> Issues,
    IReadOnlyList<string> Warnings)
{
    public static SecurityApplyResult Failed(params SecurityIssue[] issues) =>
        new(false, false, 0, 0, 0, issues, Array.Empty<string>());
}

public sealed record SecurityRevertResult(
    bool Succeeded,
    bool SnapshotFound,
    bool RestorePointCreated,
    int AsrRestored,
    int DefenderRestored,
    int MitigationsRestored,
    IReadOnlyList<SecurityIssue> Issues,
    IReadOnlyList<string> Warnings);

/// <summary>Verification of one setting against the desired state.</summary>
public sealed record SecurityVerificationItem(
    SecurityArea Area,
    string Subject,
    bool Ok,
    string Expected,
    string Actual);

public sealed record SecurityVerification(
    IReadOnlyList<SecurityVerificationItem> Items,
    bool TamperProtectionEnabled,
    RestorePointStatus RestorePoint)
{
    public bool Succeeded => Items.All(item => item.Ok);
}
