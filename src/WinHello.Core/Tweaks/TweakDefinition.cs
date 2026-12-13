using System.Text.Json;
using WinHello.Core.Models;

namespace WinHello.Core.Tweaks;

/// <summary>A single declarative registry tweak.</summary>
public sealed class TweakDefinition
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public TweakCategory Category { get; init; }

    /// <summary>Profiles the tweak applies to. Empty means every profile.</summary>
    public IReadOnlyList<DeviceProfile> Tags { get; init; } = Array.Empty<DeviceProfile>();

    /// <summary>Registry key path, for example <c>HKLM64\Software\Policies\...</c>.</summary>
    public required string Registry { get; init; }

    /// <summary>Value name; <see langword="null"/> or empty means the default value.</summary>
    public string? Value { get; init; }

    public TweakValueKind Type { get; init; }

    /// <summary>Desired value. Interpreted according to <see cref="Type"/>.</summary>
    public required JsonElement Data { get; init; }

    /// <summary>
    /// Windows default used by a future "reset to default" action.
    /// A JSON <c>null</c> means the value should be removed.
    /// </summary>
    public JsonElement? DefaultValue { get; init; }

    public bool RequiresRestart { get; init; }

    public bool RequiresAdmin { get; init; } = true;
}
