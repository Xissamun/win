using System.Text.Json;

namespace WinHello.Core.Tweaks;

/// <summary>A typed registry value as used by the tweak engine.</summary>
public sealed record RegistryValueData(TweakValueKind Kind, object Value);

/// <summary>Serializable representation of a registry value (used by the journal).</summary>
public sealed class RegistryValueSnapshot
{
    public TweakValueKind Kind { get; init; }

    public JsonElement Value { get; init; }
}

/// <summary>Value equality that understands the array payloads used by the registry.</summary>
public static class RegistryValueComparer
{
    public static bool AreEqual(RegistryValueData? left, RegistryValueData? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        if (left.Kind != right.Kind)
        {
            return false;
        }

        return (left.Value, right.Value) switch
        {
            (byte[] a, byte[] b) => a.AsSpan().SequenceEqual(b),
            (string[] a, string[] b) => a.SequenceEqual(b, StringComparer.Ordinal),
            (int a, int b) => a == b,
            (long a, long b) => a == b,
            (string a, string b) => string.Equals(a, b, StringComparison.Ordinal),
            _ => Equals(left.Value, right.Value),
        };
    }
}
