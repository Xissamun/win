using System.Security.Principal;
using WinHello.Core.Models;

namespace WinHello.Cli.Commands;

/// <summary>Small helper for parsing <c>--option value</c> and <c>--flag</c> arguments.</summary>
internal static class CommandLine
{
    public static Dictionary<string, string?> ParseOptions(string[] args, int startIndex)
    {
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (var i = startIndex; i < args.Length; i++)
        {
            var token = args[i];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Unexpected argument '{token}'. Options must start with '--'.");
            }

            var name = token[2..];
            if (name.Length == 0)
            {
                throw new ArgumentException("Empty option name.");
            }

            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                options[name] = args[++i];
            }
            else
            {
                options[name] = null;
            }
        }

        return options;
    }

    public static bool HasFlag(IReadOnlyDictionary<string, string?> options, string name) =>
        options.ContainsKey(name);

    public static string? GetValue(IReadOnlyDictionary<string, string?> options, string name) =>
        options.TryGetValue(name, out var value) ? value : null;

    public static DeviceProfile ParseProfile(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "common" => DeviceProfile.Common,
        "desktop" => DeviceProfile.Desktop,
        "laptop" => DeviceProfile.Laptop,
        _ => throw new ArgumentException($"Unknown profile '{value}'. Use common, desktop or laptop."),
    };

    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
