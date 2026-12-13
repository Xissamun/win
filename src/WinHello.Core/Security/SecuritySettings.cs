namespace WinHello.Core.Security;

/// <summary>The three declarative documents that make up the security configuration.</summary>
public sealed record SecuritySettings(
    AsrRulesDocument Asr,
    DefenderSettingsDocument Defender,
    ExploitProtectionDocument ExploitProtection)
{
    public static SecuritySettings Empty { get; } = new(
        new AsrRulesDocument(),
        new DefenderSettingsDocument(),
        new ExploitProtectionDocument());
}
