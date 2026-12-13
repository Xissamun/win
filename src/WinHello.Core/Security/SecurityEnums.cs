using System.Text.Json.Serialization;

namespace WinHello.Core.Security;

/// <summary>Attack Surface Reduction rule mode (maps to the Defender action value).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AsrRuleMode>))]
public enum AsrRuleMode
{
    Off = 0,
    Block = 1,
    Audit = 2,
    Warn = 6,
}

/// <summary>Logical part of the security configuration, used by plans and reports.</summary>
public enum SecurityArea
{
    AttackSurfaceReduction = 0,
    DefenderPreferences = 1,
    ExploitProtection = 2,
    RestorePoint = 3,
    TamperProtection = 4,
}

/// <summary>Helpers for ASR action numbers exchanged with Defender.</summary>
public static class AsrModes
{
    public static int ToAction(AsrRuleMode mode) => (int)mode;

    public static AsrRuleMode? FromAction(int action) => action switch
    {
        0 => AsrRuleMode.Off,
        1 => AsrRuleMode.Block,
        2 => AsrRuleMode.Audit,
        6 => AsrRuleMode.Warn,
        _ => null,
    };

    /// <summary>Human readable mode; unknown action numbers are shown as-is.</summary>
    public static string Format(int action) =>
        FromAction(action)?.ToString() ?? $"Unknown({action})";
}
