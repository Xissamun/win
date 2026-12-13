namespace WinHello.Core.Tweaks;

/// <summary>Persisted record of applied tweaks, used to restore previous values.</summary>
public sealed class TweakJournal
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;

    public List<TweakJournalEntry> Entries { get; init; } = new();
}

/// <summary>Original state of a single value captured before it was first modified.</summary>
public sealed class TweakJournalEntry
{
    public required string TweakId { get; init; }

    /// <summary>Original registry path as written in the tweak definition.</summary>
    public required string RegistryPath { get; init; }

    public string? ValueName { get; init; }

    /// <summary>Whether the value existed before the first modification.</summary>
    public bool ExistedBefore { get; init; }

    /// <summary>The original value, or <see langword="null"/> when it did not exist.</summary>
    public RegistryValueSnapshot? PreviousValue { get; init; }

    /// <summary>The value written by the last apply (informational).</summary>
    public required RegistryValueSnapshot AppliedValue { get; init; }

    public DateTimeOffset AppliedAt { get; init; }
}
