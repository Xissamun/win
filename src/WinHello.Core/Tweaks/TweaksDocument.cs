using WinHello.Core.Models;

namespace WinHello.Core.Tweaks;

/// <summary>The root document stored in <c>data/tweaks.json</c>.</summary>
public sealed class TweaksDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public IReadOnlyList<TweakDefinition> Tweaks { get; init; } = Array.Empty<TweakDefinition>();

    /// <summary>Returns the tweaks that apply to the selected device profile.</summary>
    public IEnumerable<TweakDefinition> ForProfile(DeviceProfile profile) =>
        Tweaks.Where(tweak => AppliesTo(tweak, profile));

    public static bool AppliesTo(TweakDefinition tweak, DeviceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(tweak);

        if (tweak.Tags.Count == 0)
        {
            return true;
        }

        return tweak.Tags.Contains(DeviceProfile.Common) || tweak.Tags.Contains(profile);
    }
}
