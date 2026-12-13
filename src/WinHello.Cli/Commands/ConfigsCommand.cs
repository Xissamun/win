using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Deployment;
using WinHello.Core.Git;
using WinHello.Core.Models;
using WinHello.Infrastructure.Deployment;
using WinHello.Infrastructure.Locations;

namespace WinHello.Cli.Commands;

internal static class ConfigsCommand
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

        var options = CommandLine.ParseOptions(args, startIndex: 2);
        var manifestPath = WorkspaceLocator.FindFile(
            "data/manifest.json",
            CommandLine.GetValue(options, "file"));

        string configsRoot;
        try
        {
            configsRoot = WorkspaceLocator.FindDirectory(
                "configs",
                CommandLine.GetValue(options, "root"));
        }
        catch (DirectoryNotFoundException)
        {
            Console.Error.WriteLine(
                "Каталог configs не найден. Укажите его явно: --root <путь к configs>.");
            return 2;
        }

        var profile = CommandLine.ParseProfile(CommandLine.GetValue(options, "profile"));

        var loader = provider.GetRequiredService<DeploymentDataLoader>();
        var manifest = loader.LoadManifest(manifestPath);

        var validation = ConfigManifestValidator.Validate(manifest);
        if (subcommand is not ("validate" or "add") && validation.Count > 0)
        {
            foreach (var error in validation)
            {
                Console.Error.WriteLine($"Validation: {error}");
            }

            return 1;
        }

        return subcommand switch
        {
            "list" => List(manifest, profile, manifestPath),
            "validate" => Validate(validation, manifestPath),
            "plan" => await PlanAsync(provider, manifest, configsRoot, profile),
            "apply" => await ApplyAsync(
                provider, manifest, configsRoot, profile,
                CommandLine.HasFlag(options, "dry-run")),
            "backup" => await BackupAsync(
                provider, manifest, configsRoot, profile,
                CommandLine.HasFlag(options, "dry-run")),
            "add" => Add(provider, manifestPath, configsRoot, options),
            "sync" => await SyncAsync(
                provider,
                manifest,
                configsRoot,
                profile,
                CommandLine.GetValue(options, "message") ?? "configs: sync from " + Environment.MachineName),
            _ => Unknown(subcommand),
        };
    }

    private static int List(ManifestDocument manifest, DeviceProfile profile, string path)
    {
        var entries = manifest.ForProfile(profile).ToList();
        Console.WriteLine($"Manifest: {path}");
        Console.WriteLine($"Profile : {profile}");
        Console.WriteLine();

        foreach (var entry in entries)
        {
            Console.WriteLine($"[{entry.Strategy}] {entry.Id}");
            Console.WriteLine($"    {entry.Source} -> {entry.Target}");
            if (entry.Processes.Count > 0)
            {
                Console.WriteLine($"    процессы: {string.Join(", ", entry.Processes)}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"{entries.Count} файл(ов).");
        return 0;
    }

    private static int Validate(IReadOnlyList<string> errors, string path)
    {
        if (errors.Count == 0)
        {
            Console.WriteLine($"OK: манифест валиден ({path}).");
            return 0;
        }

        foreach (var error in errors)
        {
            Console.Error.WriteLine(error);
        }

        return 1;
    }

    private static int Add(
        IServiceProvider provider,
        string manifestPath,
        string configsRoot,
        IReadOnlyDictionary<string, string?> options)
    {
        var source = CommandLine.GetValue(options, "source");
        if (string.IsNullOrWhiteSpace(source))
        {
            Console.Error.WriteLine("Укажи файл для добавления: --source <путь к файлу>.");
            return 2;
        }

        if (!Enum.TryParse<ConfigApplyStrategy>(
                CommandLine.GetValue(options, "strategy") ?? "overwrite", ignoreCase: true, out var strategy))
        {
            Console.Error.WriteLine("Неизвестная стратегия. Используй overwrite, jsonMerge или textAppend.");
            return 2;
        }

        var profile = CommandLine.ParseProfile(CommandLine.GetValue(options, "profile"));
        var processes = (CommandLine.GetValue(options, "processes") ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var request = new ConfigCatalogAddRequest(
            Path.GetFullPath(source),
            CommandLine.GetValue(options, "target"),
            CommandLine.GetValue(options, "id"),
            strategy,
            new[] { profile },
            processes);

        var service = provider.GetRequiredService<IConfigCatalogService>();
        var result = service.Add(request, configsRoot, manifestPath);

        if (!result.Succeeded)
        {
            Console.Error.WriteLine($"Не удалось добавить конфиг: {result.Error}");
            return 1;
        }

        Console.WriteLine($"Добавлено: {result.Id}");
        Console.WriteLine($"    {result.Source} -> {result.Target}");
        return 0;
    }

    private static async Task<int> PlanAsync(
        IServiceProvider provider,
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile)
    {
        var service = provider.GetRequiredService<IConfigDeploymentService>();
        var plan = await service.PlanAsync(manifest, configsRoot, profile);
        PrintPlan(plan);
        return plan.Errors == 0 ? 0 : 1;
    }

    private static async Task<int> ApplyAsync(
        IServiceProvider provider,
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile,
        bool dryRun)
    {
        var service = provider.GetRequiredService<IConfigDeploymentService>();
        var plan = await service.PlanAsync(manifest, configsRoot, profile);

        if (dryRun)
        {
            Console.WriteLine("Dry run: файлы не записываются.");
            PrintPlan(plan);
            return plan.Errors == 0 ? 0 : 1;
        }

        var result = await service.ApplyAsync(plan);
        PrintResult(result);
        return result.Succeeded ? 0 : 1;
    }

    private static async Task<int> BackupAsync(
        IServiceProvider provider,
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile,
        bool dryRun)
    {
        var service = provider.GetRequiredService<IConfigBackupService>();
        var plan = await service.PlanAsync(manifest, configsRoot, profile);

        if (dryRun)
        {
            Console.WriteLine("Dry run: репозиторий не изменяется.");
            PrintPlan(plan);
            return plan.Errors == 0 ? 0 : 1;
        }

        var result = await service.BackupAsync(plan);
        PrintResult(result);
        return result.Succeeded ? 0 : 1;
    }

    private static async Task<int> SyncAsync(
        IServiceProvider provider,
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile,
        string message)
    {
        var backup = provider.GetRequiredService<IConfigBackupService>();
        var git = provider.GetRequiredService<IGitService>();

        var plan = await backup.PlanAsync(manifest, configsRoot, profile);
        PrintPlan(plan);

        if (plan.Changes == 0)
        {
            Console.WriteLine("Изменений нет: синхронизация не требуется.");
            return 0;
        }

        var result = await backup.BackupAsync(plan);
        PrintResult(result);
        if (!result.Succeeded)
        {
            return 1;
        }

        var workingDirectory = Path.GetFullPath(Path.Combine(configsRoot, ".."));
        var commit = await git.CommitAsync(workingDirectory, message);
        if (!commit.Succeeded)
        {
            Console.Error.WriteLine($"git commit: {commit.Error}");
            return 1;
        }

        Console.WriteLine(commit.Output);
        var push = await git.PushAsync(workingDirectory);
        Console.WriteLine(push.Succeeded ? push.Output : push.Error);
        return push.Succeeded ? 0 : 1;
    }

    private static void PrintPlan(ConfigPlan plan)
    {
        foreach (var item in plan.Items)
        {
            var status = item.Status switch
            {
                ConfigSyncStatus.New => "NEW     ",
                ConfigSyncStatus.Modified => "CHANGED ",
                ConfigSyncStatus.Unchanged => "SAME    ",
                ConfigSyncStatus.MissingSource => "MISSING ",
                ConfigSyncStatus.MissingTarget => "NO-DST  ",
                _ => "ERROR   ",
            };

            Console.WriteLine($"{status} {item.Entry.Id}");
            Console.WriteLine($"    {item.SourcePath} -> {item.TargetPath}");
            if (item.Error is not null)
            {
                Console.WriteLine($"    ! {item.Error}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"{plan.Items.Count} файл(ов), изменений: {plan.Changes}, ошибок: {plan.Errors}.");
    }

    private static void PrintResult(ConfigApplyResult result)
    {
        Console.WriteLine(
            $"Создано: {result.Created}, изменено: {result.Applied}, " +
            $"без изменений: {result.Skipped}, ошибок: {result.Failed}.");

        foreach (var item in result.Items.Where(item => item.Error is not null))
        {
            Console.Error.WriteLine($"  ! {item.Entry.Id}: {item.Error}");
        }
    }

    private static int Unknown(string subcommand)
    {
        Console.Error.WriteLine($"Неизвестная подкоманда configs '{subcommand}'.");
        PrintUsage();
        return 2;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  winhello configs list     [--profile common|desktop|laptop] [--file path]");
        Console.WriteLine("  winhello configs validate [--file path]");
        Console.WriteLine("  winhello configs plan     [--profile ...] [--root configs]");
        Console.WriteLine("  winhello configs apply    [--profile ...] [--root configs] [--dry-run]");
        Console.WriteLine("  winhello configs backup   [--profile ...] [--root configs] [--dry-run]");
        Console.WriteLine("  winhello configs add      --source file [--target path] [--id id]");
        Console.WriteLine("                            [--strategy overwrite|jsonMerge|textAppend]");
        Console.WriteLine("                            [--profile ...] [--processes \"App1,App2\"] [--root configs]");
        Console.WriteLine("  winhello configs sync     [--profile ...] [--root configs] [--message text]");
    }
}
