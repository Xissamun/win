namespace WinHello.Core.Security;

/// <summary>Root document of <c>data/asr-rules.json</c>.</summary>
public sealed class AsrRulesDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public string? Source { get; init; }

    /// <summary>Mode used when a rule does not specify its own.</summary>
    public AsrRuleMode DefaultMode { get; init; } = AsrRuleMode.Block;

    /// <summary>Every rule GUID managed by WinHello; unrelated rules are never touched.</summary>
    public IReadOnlyList<string> ManagedRuleIds { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AsrRuleDefinition> Rules { get; init; } = Array.Empty<AsrRuleDefinition>();
}

/// <summary>A single Microsoft Defender ASR rule.</summary>
public sealed class AsrRuleDefinition
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>When omitted, <see cref="AsrRulesDocument.DefaultMode"/> is used.</summary>
    public AsrRuleMode? Mode { get; init; }

    public string? Tier { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();

    public string? Reason { get; init; }
}
