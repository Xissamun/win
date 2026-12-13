namespace WinHello.Core.Tweaks;

/// <summary>One tweak with its current state relative to the desired state.</summary>
public sealed record TweakPlanItem(
    TweakDefinition Tweak,
    RegistryValueData? Desired,
    RegistryValueData? Current,
    bool NeedsChange,
    string? Error = null);

/// <summary>A per-tweak failure recorded while applying or reverting.</summary>
public sealed record TweakOperationError(string TweakId, string Message);

public sealed record TweakApplyResult(
    int Applied,
    int AlreadyApplied,
    int Failed,
    IReadOnlyList<TweakOperationError> Errors)
{
    public bool Succeeded => Failed == 0;
}

public sealed record TweakRevertResult(
    int Reverted,
    int Failed,
    IReadOnlyList<TweakOperationError> Errors)
{
    public bool Succeeded => Failed == 0;
}
