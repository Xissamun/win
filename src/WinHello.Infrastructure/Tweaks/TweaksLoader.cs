using System.Text.Json;
using WinHello.Core.Json;
using WinHello.Core.Tweaks;

namespace WinHello.Infrastructure.Tweaks;

/// <summary>Loads a <see cref="TweaksDocument"/> from a JSON file.</summary>
public sealed class TweaksLoader
{
    public TweaksDocument Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var stream = File.OpenRead(path);
        return Deserialize(stream);
    }

    public TweaksDocument Deserialize(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        return JsonSerializer.Deserialize<TweaksDocument>(stream, JsonDefaults.Options)
            ?? throw new InvalidDataException("The tweaks document is empty or invalid.");
    }
}
