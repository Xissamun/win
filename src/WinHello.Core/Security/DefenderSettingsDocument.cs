namespace WinHello.Core.Security;

/// <summary>Root document of <c>data/defender.json</c>.</summary>
public sealed class DefenderSettingsDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<DefenderSetting> Settings { get; init; } = Array.Empty<DefenderSetting>();
}

/// <summary>A single <c>Set-MpPreference</c> setting expressed with its friendly value.</summary>
public sealed class DefenderSetting
{
    public required string Name { get; init; }

    /// <summary>Friendly value, for example <c>Enabled</c>, <c>High</c> or <c>SendSafeSamples</c>.</summary>
    public required string Value { get; init; }

    public string? Reason { get; init; }
}
