using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Models;
using WinHello.Core.Tweaks;
using WinHello.Infrastructure.Tweaks;

namespace WinHello.Cli.Commands;

internal static class TweaksCommand
{
    public static async Task<int> RunAsync(string[] args, IServiceProvider provider)
    {
        if (args.Length < 2)
        {
            PrintUsage();
            return 2;
        }

        var subcommand = args[1].ToLowerInvariant();
        if (subcommand is "help" or "-h" or "--help")
        {
            PrintUsage();
            return 0;
        }

        if (subcommand == "revert")
        {
            return await RevertAsync(provider);
        }

        var options = CommandLine.ParseOptions(args, startIndex: 2);
        var profile = CommandLine.ParseProfile(CommandLine.GetValue(options, "profile"));
        var file = DataFileLocator.Find("tweaks.json", CommandLine.GetValue(options, "file"));

        var loader = provider.GetRequiredService<TweaksLoader>();
        var document = loader.Load(file);

        var validation = TweakValidator.Validate(document);
        if (validation.Count > 0)
        {
            foreach (var error in validation)
            {
                Console.Error.WriteLine($"Validation: {error}");
            }

            return 1;
        }

        return subcommand switch
        {
            "list" => List(document, profile, file),
            "plan" => Plan(provider, document, profile),
            "apply" => await ApplyAsync(provider, document, profile, CommandLine.HasFlag(options, "dry-run")),
            "validate" => Validate(document, file),
            _ => Unknown(subcommand),
        };
    }

    private static int List(TweaksDocument document, DeviceProfile profile, string file)
    {
        var tweaks = document.ForProfile(profile).ToList();
        Console.WriteLine($"Tweaks: {file}");
        Console.WriteLine($"Profile: {profile}");
        Console.WriteLine();

        foreach (var tweak in tweaks)
        {
            var value = TweakValueConverter.Format(TweakValueConverter.FromJson(tweak.Type, tweak.Data));
            var name = string.IsNullOrEmpty(tweak.Value) ? "(default)" : tweak.Value;
            Console.WriteLine($"[{tweak.Category}] {tweak.Id}");
            Console.WriteLine($"    {tweak.Name}");
            Console.WriteLine($"    {tweak.Registry} :: {name} ({tweak.Type}) = {value}");
        }

        Console.WriteLine();
        Console.WriteLine($"{tweaks.Count} tweak(s).");
        return 0;
    }

    private static int Plan(IServiceProvider provider, TweaksDocument document, DeviceProfile profile)
    {
        var service = provider.GetRequiredService<ITweakService>();
        var items = service.Plan(document, profile);
        var changes = 0;

        foreach (var item in items)
        {
            if (item.Error is not null)
            {
                Console.WriteLine($"  ! {item.Tweak.Id}: {item.Error}");
                continue;
            }

            if (!item.NeedsChange)
            {
                continue;
            }

            changes++;
            Console.WriteLine($"CHANGE {item.Tweak.Id}");
            Console.WriteLine($"    current: {Format(item.Current)}");
            Console.WriteLine($"    desired: {Format(item.Desired)}");
        }

        Console.WriteLine();
        Console.WriteLine($"{items.Count} tweak(s), {changes} change(s).");
        return 0;
    }

    private static async Task<int> ApplyAsync(
        IServiceProvider provider,
        TweaksDocument document,
        DeviceProfile profile,
        bool dryRun)
    {
        if (dryRun)
        {
            Console.WriteLine("Dry run: no changes will be written.");
            return Plan(provider, document, profile);
        }

        if (!CommandLine.IsElevated())
        {
            Console.Error.WriteLine("Warning: process is not elevated; machine-wide writes may fail.");
        }

        var service = provider.GetRequiredService<ITweakService>();
        var result = await service.ApplyAsync(document, profile);

        Console.WriteLine(
            $"Applied: {result.Applied}, already applied: {result.AlreadyApplied}, failed: {result.Failed}.");

        foreach (var error in result.Errors)
        {
            Console.Error.WriteLine($"  ! {error.TweakId}: {error.Message}");
        }

        return result.Succeeded ? 0 : 1;
    }

    private static async Task<int> RevertAsync(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<ITweakService>();
        var journal = await service.GetJournalAsync();
        if (journal is null || journal.Entries.Count == 0)
        {
            Console.WriteLine("Nothing to revert.");
            return 0;
        }

        if (!CommandLine.IsElevated())
        {
            Console.Error.WriteLine("Warning: process is not elevated; machine-wide writes may fail.");
        }

        var result = await service.RevertAsync();
        Console.WriteLine($"Reverted: {result.Reverted}, failed: {result.Failed}.");

        foreach (var error in result.Errors)
        {
            Console.Error.WriteLine($"  ! {error.TweakId}: {error.Message}");
        }

        return result.Succeeded ? 0 : 1;
    }

    private static int Validate(TweaksDocument document, string file)
    {
        Console.WriteLine($"OK: {document.Tweaks.Count} tweak(s) valid ({file}).");
        return 0;
    }

    private static int Unknown(string subcommand)
    {
        Console.Error.WriteLine($"Unknown tweaks subcommand '{subcommand}'.");
        PrintUsage();
        return 2;
    }

    private static string Format(RegistryValueData? data) =>
        data is null ? "(absent)" : TweakValueConverter.Format(data);

    private static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  winhello tweaks list     [--profile common|desktop|laptop] [--file path]");
        Console.WriteLine("  winhello tweaks plan     [--profile common|desktop|laptop] [--file path]");
        Console.WriteLine("  winhello tweaks apply    [--profile common|desktop|laptop] [--file path] [--dry-run]");
        Console.WriteLine("  winhello tweaks revert");
        Console.WriteLine("  winhello tweaks validate [--file path]");
    }
}
