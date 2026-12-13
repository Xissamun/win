using System.Globalization;
using System.Text.Json;

namespace WinHello.Core.Tweaks;

/// <summary>
/// Converts between the JSON representation used in <c>tweaks.json</c>, the typed
/// <see cref="RegistryValueData"/> used by the engine, and journal snapshots.
/// </summary>
public static class TweakValueConverter
{
    public static RegistryValueData FromJson(TweakValueKind kind, JsonElement element) =>
        new(kind, Parse(kind, element));

    public static RegistryValueSnapshot ToSnapshot(RegistryValueData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var element = data.Kind == TweakValueKind.Binary
            ? JsonSerializer.SerializeToElement(Convert.ToHexString((byte[])data.Value))
            : JsonSerializer.SerializeToElement(data.Value, data.Value.GetType());

        return new RegistryValueSnapshot { Kind = data.Kind, Value = element };
    }

    public static RegistryValueData FromSnapshot(RegistryValueSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new RegistryValueData(snapshot.Kind, Parse(snapshot.Kind, snapshot.Value));
    }

    public static string Format(RegistryValueData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        return data.Kind switch
        {
            TweakValueKind.Binary => Convert.ToHexString((byte[])data.Value),
            TweakValueKind.MultiString => string.Join("; ", (string[])data.Value),
            _ => Convert.ToString(data.Value, CultureInfo.InvariantCulture) ?? string.Empty,
        };
    }

    private static object Parse(TweakValueKind kind, JsonElement element) => kind switch
    {
        TweakValueKind.Dword => ReadInt32(element),
        TweakValueKind.Qword => ReadInt64(element),
        TweakValueKind.String or TweakValueKind.ExpandString => ReadString(element),
        TweakValueKind.MultiString => ReadMultiString(element),
        TweakValueKind.Binary => ReadBinary(element),
        _ => throw new FormatException($"Unsupported tweak value kind '{kind}'."),
    };

    private static int ReadInt32(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out var value))
        {
            throw new FormatException("Expected a 32-bit integer value.");
        }

        return value;
    }

    private static long ReadInt64(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt64(out var value))
        {
            throw new FormatException("Expected a 64-bit integer value.");
        }

        return value;
    }

    private static string ReadString(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            throw new FormatException("Expected a string value.");
        }

        return element.GetString() ?? string.Empty;
    }

    private static string[] ReadMultiString(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException("Expected an array of strings.");
        }

        return element.EnumerateArray()
            .Select(item => item.ValueKind == JsonValueKind.String
                ? item.GetString() ?? string.Empty
                : throw new FormatException("Multi-string items must be strings."))
            .ToArray();
    }

    private static byte[] ReadBinary(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray()
                .Select(item => item.ValueKind == JsonValueKind.Number && item.TryGetByte(out var b)
                    ? b
                    : throw new FormatException("Binary array items must be bytes (0-255)."))
                .ToArray();
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            var cleaned = (element.GetString() ?? string.Empty)
                .Replace("0x", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace(" ", string.Empty, StringComparison.Ordinal)
                .Replace("-", string.Empty, StringComparison.Ordinal)
                .Replace(":", string.Empty, StringComparison.Ordinal)
                .Replace(",", string.Empty, StringComparison.Ordinal);

            if (cleaned.Length == 0 || cleaned.Length % 2 != 0)
            {
                throw new FormatException("Binary hex string must contain an even number of digits.");
            }

            return Convert.FromHexString(cleaned);
        }

        throw new FormatException("Expected a hex string or an array of bytes for a binary value.");
    }
}
