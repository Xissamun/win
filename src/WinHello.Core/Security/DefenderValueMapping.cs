namespace WinHello.Core.Security;

/// <summary>
/// Converts between friendly Defender values used in JSON and the numeric
/// values reported by <c>Get-MpPreference</c>.
/// </summary>
public static class DefenderValueMapping
{
    /// <summary>Names supported by both <c>Get-MpPreference</c> and <c>Set-MpPreference</c>.</summary>
    public static IReadOnlyList<string> SupportedNames { get; } = new[]
    {
        "PUAProtection",
        "EnableNetworkProtection",
        "CloudBlockLevel",
        "SubmitSamplesConsent",
    };

    private static readonly Dictionary<string, Dictionary<string, int>> Values =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["PUAProtection"] = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Disabled"] = 0,
                ["Enabled"] = 1,
                ["AuditMode"] = 2,
            },
            ["EnableNetworkProtection"] = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Disabled"] = 0,
                ["Enabled"] = 1,
                ["AuditMode"] = 2,
            },
            ["CloudBlockLevel"] = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Default"] = 0,
                ["Moderate"] = 1,
                ["High"] = 2,
                ["HighPlus"] = 4,
                ["ZeroTolerance"] = 6,
            },
            ["SubmitSamplesConsent"] = new(StringComparer.OrdinalIgnoreCase)
            {
                ["AlwaysPrompt"] = 0,
                ["SendSafeSamples"] = 1,
                ["NeverSend"] = 2,
                ["SendAllSamples"] = 3,
            },
        };

    public static bool IsSupportedName(string? name) =>
        name is not null && Values.ContainsKey(name);

    public static bool TryGetValue(string name, string value, out int numeric)
    {
        numeric = default;

        if (!Values.TryGetValue(name, out var map))
        {
            return false;
        }

        if (map.TryGetValue(value, out numeric))
        {
            return true;
        }

        return int.TryParse(value, out numeric) && map.ContainsValue(numeric);
    }

    /// <summary>Friendly name for a numeric value, or the number when unknown.</summary>
    public static string Format(string name, int value)
    {
        if (Values.TryGetValue(name, out var map))
        {
            foreach (var pair in map)
            {
                if (pair.Value == value)
                {
                    return pair.Key;
                }
            }
        }

        return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
