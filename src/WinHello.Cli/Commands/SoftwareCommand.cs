using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Models;
using WinHello.Core.Software;
using WinHello.Infrastructure.Deployment;
using WinHello.Infrastructure.Locations;

namespace WinHello.Cli.Commands;

internal static class SoftwareCommand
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
        var profile = CommandLine.ParseProfile(CommandLine.GetValue(options, "profile"));
        var loader = provider.GetRequiredService<DeploymentDataLoader>();

        switch (subcommand)
        {
            case "list":
            {
                var document = loader.LoadWinget(WingetFile(options));
                PrintWinget(document, profile);
                return 0;
            }

            case "validate":
                return Validate(loader, options);

            case "installed":
                return await InstalledAsync(provider);

            case "upgrades":
                return await UpgradesAsync(provider);

            case "install":
                return await InstallAsync(provider, loader, options, profile);

            case "upgrade":
                return await UpgradeAsync(provider);

            case "export":
                return await ExportAsync(provider, options);

            case "github":
                return await GithubAsync(provider, loader, options, profile);

            case "download":
                return await DownloadAsync(provider, loader, options);

            case "manual":
            {
                var document = loader.LoadManual(WorkspaceLocator.FindFile(
                    "data/manual.json", CommandLine.GetValue(options, "file")));
                PrintManual(document, profile);
                return 0;
            }

            default:
                Console.Error.WriteLine($"Неизвестная подкоманда software '{subcommand}'.");
                PrintUsage();
                return 2;
        }
    }

    private static string WingetFile(IReadOnlyDictionary<string, string?> options) =>
        WorkspaceLocator.FindFile("data/winget.json", CommandLine.GetValue(options, "file"));

    private static int Validate(DeploymentDataLoader loader, IReadOnlyDictionary<string, string?> options)
    {
        var errors = new List<string>();
        errors.AddRange(SoftwareValidator.Validate(loader.LoadWinget(WingetFile(options))));
        errors.AddRange(SoftwareValidator.Validate(loader.LoadGithub(WorkspaceLocator.FindFile(
            "data/github.json", CommandLine.GetValue(options, "file")))));
        errors.AddRange(SoftwareValidator.Validate(loader.LoadManual(WorkspaceLocator.FindFile(
            "data/manual.json", CommandLine.GetValue(options, "file")))));

        if (errors.Count == 0)
        {
            Console.WriteLine("OK: каталоги winget/github/manual валидны.");
            return 0;
        }

        foreach (var error in errors)
        {
            Console.Error.WriteLine(error);
        }

        return 1;
    }

    private static async Task<int> InstalledAsync(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<ISoftwareService>();
        if (!await service.IsWingetAvailableAsync())
        {
            Console.Error.WriteLine("winget недоступен.");
            return 1;
        }

        foreach (var package in await service.ListInstalledAsync())
        {
            Console.WriteLine($"{package.Id,-55} {package.Version}");
        }

        return 0;
    }

    private static async Task<int> UpgradesAsync(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<ISoftwareService>();
        var upgrades = await service.ListUpgradesAsync();
        if (upgrades.Count == 0)
        {
            Console.WriteLine("Обновлений нет.");
            return 0;
        }

        foreach (var package in upgrades)
        {
            Console.WriteLine($"{package.Id,-55} {package.Version} -> {package.AvailableVersion}");
        }

        return 0;
    }

    private static async Task<int> InstallAsync(
        IServiceProvider provider,
        DeploymentDataLoader loader,
        IReadOnlyDictionary<string, string?> options,
        DeviceProfile profile)
    {
        var document = loader.LoadWinget(WingetFile(options));
        var service = provider.GetRequiredService<ISoftwareService>();

        var id = CommandLine.GetValue(options, "id");
        var all = CommandLine.HasFlag(options, "all");

        var targets = all
            ? document.ForProfile(profile).Where(package => !package.Optional).ToList()
            : document.Packages.Where(package =>
                    string.Equals(package.Id, id, StringComparison.OrdinalIgnoreCase))
                .ToList();

        if (targets.Count == 0)
        {
            Console.Error.WriteLine("Укажите --id <package> или --all.");
            return 2;
        }

        var failed = 0;
        foreach (var package in targets)
        {
            Console.WriteLine($"Установка {package.Name ?? package.Id}...");
            var result = await service.InstallAsync(package, Console.WriteLine);
            if (!result.Succeeded)
            {
                failed++;
                Console.Error.WriteLine($"  ! {package.Id}: {result.Error}");
            }
        }

        return failed == 0 ? 0 : 1;
    }

    private static async Task<int> UpgradeAsync(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<ISoftwareService>();
        var result = await service.UpgradeAllAsync(Console.WriteLine);
        return result.Succeeded ? 0 : 1;
    }

    private static async Task<int> ExportAsync(
        IServiceProvider provider,
        IReadOnlyDictionary<string, string?> options)
    {
        var path = CommandLine.GetValue(options, "path");
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.Error.WriteLine("Укажите --path <файл>.");
            return 2;
        }

        var service = provider.GetRequiredService<ISoftwareService>();
        var result = await service.ExportAsync(Path.GetFullPath(path));
        Console.WriteLine(result.Succeeded ? $"Экспорт: {Path.GetFullPath(path)}" : result.Error);
        return result.Succeeded ? 0 : 1;
    }

    private static async Task<int> GithubAsync(
        IServiceProvider provider,
        DeploymentDataLoader loader,
        IReadOnlyDictionary<string, string?> options,
        DeviceProfile profile)
    {
        var document = loader.LoadGithub(WorkspaceLocator.FindFile(
            "data/github.json", CommandLine.GetValue(options, "file")));
        var service = provider.GetRequiredService<IGithubReleaseService>();

        foreach (var package in document.ForProfile(profile))
        {
            var asset = await service.FindLatestAssetAsync(package);
            Console.WriteLine(asset is null
                ? $"{package.Id,-20} нет подходящего файла"
                : $"{package.Id,-20} {asset.Name} ({asset.Size} байт)");
        }

        return 0;
    }

    private static async Task<int> DownloadAsync(
        IServiceProvider provider,
        DeploymentDataLoader loader,
        IReadOnlyDictionary<string, string?> options)
    {
        var document = loader.LoadGithub(WorkspaceLocator.FindFile(
            "data/github.json", CommandLine.GetValue(options, "file")));
        var id = CommandLine.GetValue(options, "id");
        var package = document.Packages.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));

        if (package is null)
        {
            Console.Error.WriteLine("Укажите --id <package> из github.json.");
            return 2;
        }

        var destination = CommandLine.GetValue(options, "destination") ??
            Path.Combine(Path.GetTempPath(), "winhello-downloads");

        var service = provider.GetRequiredService<IGithubReleaseService>();
        var result = await service.DownloadAsync(package, destination);
        if (!result.Succeeded)
        {
            Console.Error.WriteLine(result.Error);
            return 1;
        }

        Console.WriteLine($"Скачано: {result.FilePath} ({result.Size} байт).");
        return 0;
    }

    private static void PrintWinget(WingetDocument document, DeviceProfile profile)
    {
        foreach (var package in document.ForProfile(profile))
        {
            var optional = package.Optional ? " (опционально)" : string.Empty;
            Console.WriteLine($"{package.Id,-55} {package.Name}{optional}");
        }
    }

    private static void PrintManual(ManualDocument document, DeviceProfile profile)
    {
        foreach (var item in document.ForProfile(profile))
        {
            Console.WriteLine($"{item.Id,-25} {item.Name}");
            Console.WriteLine($"    {item.Url}");
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  winhello software list      [--profile ...] [--file path]");
        Console.WriteLine("  winhello software validate  [--file path]");
        Console.WriteLine("  winhello software installed");
        Console.WriteLine("  winhello software upgrades");
        Console.WriteLine("  winhello software install   (--id id | --all) [--profile ...] [--file path]");
        Console.WriteLine("  winhello software upgrade");
        Console.WriteLine("  winhello software export    --path file");
        Console.WriteLine("  winhello software github    [--profile ...] [--file path]");
        Console.WriteLine("  winhello software download  --id id [--destination path]");
        Console.WriteLine("  winhello software manual    [--profile ...] [--file path]");
    }
}
