using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Security;
using WinHello.Infrastructure.Security;

namespace WinHello.Cli.Commands;

internal static class DefenderCommand
{
    public static async Task<int> RunAsync(string[] args, IServiceProvider provider)
    {
        if (args.Length < 2 || args[1].ToLowerInvariant() is "help" or "-h" or "--help")
        {
            PrintUsage();
            return args.Length < 2 ? 2 : 0;
        }

        var subcommand = args[1].ToLowerInvariant();
        if (subcommand != "show")
        {
            Console.Error.WriteLine($"Неизвестная подкоманда defender '{subcommand}'.");
            PrintUsage();
            return 2;
        }

        var options = CommandLine.ParseOptions(args, startIndex: 2);
        var path = DataFileLocator.Find("defender.json", CommandLine.GetValue(options, "file"));
        var document = provider.GetRequiredService<SecuritySettingsLoader>()
            .LoadFile<DefenderSettingsDocument>(path);

        var names = document.Settings
            .Select(setting => setting.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        IReadOnlyDictionary<string, int>? current = null;
        var defender = provider.GetRequiredService<IDefenderProvider>();
        if (await defender.IsAvailableAsync() && names.Count > 0)
        {
            current = await defender.GetPreferencesAsync(names);
        }

        Console.WriteLine($"Defender: {path}");
        Console.WriteLine();

        foreach (var setting in document.Settings)
        {
            var desiredText = DefenderValueMapping.TryGetValue(
                setting.Name,
                setting.Value,
                out var desired)
                ? DefenderValueMapping.Format(setting.Name, desired)
                : setting.Value;

            var currentText = current is not null &&
                              current.TryGetValue(setting.Name, out var value)
                ? DefenderValueMapping.Format(setting.Name, value)
                : "недоступно";

            Console.WriteLine($"{setting.Name}");
            Console.WriteLine($"    сейчас: {currentText}");
            Console.WriteLine($"    цель  : {desiredText}");
            if (!string.IsNullOrWhiteSpace(setting.Reason))
            {
                Console.WriteLine($"    зачем : {setting.Reason}");
            }
        }

        return 0;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Использование:");
        Console.WriteLine("  winhello defender show [--file path]");
    }
}
