using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Security;
using WinHello.Infrastructure.Security;

namespace WinHello.Cli.Commands;

internal static class AsrCommand
{
    public static int Run(string[] args, IServiceProvider provider)
    {
        if (args.Length < 2 || args[1].ToLowerInvariant() is "help" or "-h" or "--help")
        {
            PrintUsage();
            return args.Length < 2 ? 2 : 0;
        }

        var subcommand = args[1].ToLowerInvariant();
        if (subcommand is not "list" and not "validate")
        {
            Console.Error.WriteLine($"Неизвестная подкоманда asr '{subcommand}'.");
            PrintUsage();
            return 2;
        }

        var options = CommandLine.ParseOptions(args, startIndex: 2);
        var path = DataFileLocator.Find("asr-rules.json", CommandLine.GetValue(options, "file"));
        var document = provider.GetRequiredService<SecuritySettingsLoader>()
            .LoadFile<AsrRulesDocument>(path);

        if (subcommand == "validate")
        {
            var errors = SecurityValidator.Validate(new SecuritySettings(
                document,
                new DefenderSettingsDocument(),
                new ExploitProtectionDocument()));

            foreach (var error in errors)
            {
                Console.Error.WriteLine($"Ошибка: {error}");
            }

            Console.WriteLine(
                errors.Count == 0
                    ? $"OK: {document.Rules.Count} правил ({path})."
                    : $"Найдено ошибок: {errors.Count}.");
            return errors.Count == 0 ? 0 : 1;
        }

        Console.WriteLine($"ASR: {path}");
        Console.WriteLine($"Правил: {document.Rules.Count}, управляемых: {document.ManagedRuleIds.Count}");
        Console.WriteLine();

        foreach (var rule in document.Rules)
        {
            var mode = rule.Mode ?? document.DefaultMode;
            Console.WriteLine($"[{mode}] {rule.Id}");
            Console.WriteLine($"    {rule.Name}");
            if (!string.IsNullOrWhiteSpace(rule.Tier))
            {
                Console.WriteLine($"    tier: {rule.Tier}");
            }

            if (!string.IsNullOrWhiteSpace(rule.Reason))
            {
                Console.WriteLine($"    причина: {rule.Reason}");
            }
        }

        return 0;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Использование:");
        Console.WriteLine("  winhello asr list     [--file path]");
        Console.WriteLine("  winhello asr validate [--file path]");
    }
}
