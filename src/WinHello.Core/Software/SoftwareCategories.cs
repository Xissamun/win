namespace WinHello.Core.Software;

/// <summary>Stable category keys used by the software catalogues.</summary>
public static class SoftwareCategories
{
    public const string Development = "development";
    public const string Browsers = "browsers";
    public const string Communication = "communication";
    public const string Media = "media";
    public const string Graphics = "graphics";
    public const string Gaming = "gaming";
    public const string Utilities = "utilities";
    public const string System = "system";
    public const string Security = "security";
    public const string Drivers = "drivers";
    public const string Runtimes = "runtimes";
    public const string Office = "office";
    public const string Network = "network";
    public const string Other = "other";

    public static IReadOnlySet<string> Known { get; } = new HashSet<string>(
        [
            Development,
            Browsers,
            Communication,
            Media,
            Graphics,
            Gaming,
            Utilities,
            System,
            Security,
            Drivers,
            Runtimes,
            Office,
            Network,
            Other,
        ],
        StringComparer.OrdinalIgnoreCase);

    public static bool IsKnown(string? category) =>
        string.IsNullOrWhiteSpace(category) || Known.Contains(category);
}
