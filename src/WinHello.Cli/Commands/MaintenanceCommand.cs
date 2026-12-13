using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Maintenance;

namespace WinHello.Cli.Commands;

internal static class MaintenanceCommand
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
        var service = provider.GetRequiredService<IMaintenanceService>();

        switch (subcommand)
        {
            case "status":
            {
                var status = await service.GetRestorePointStatusAsync();
                Console.WriteLine($"System Restore: {(status.Available ? "доступен" : "недоступен")}");
                Console.WriteLine($"Точек          : {status.Count}");
                if (status.LastCreationTime is not null)
                {
                    Console.WriteLine($"Последняя      : {status.LastCreationTime}");
                }

                if (status.Error is not null)
                {
                    Console.WriteLine($"Причина        : {status.Error}");
                }

                return status.Available ? 0 : 1;
            }

            case "restore":
            {
                var description = CommandLine.GetValue(options, "description") ??
                    "WinHello manual checkpoint";
                var result = await service.CreateRestorePointAsync(description);
                if (!result.Created)
                {
                    Console.Error.WriteLine(result.Error ?? "Точка восстановления не создана.");
                    return 1;
                }

                Console.WriteLine($"Точка восстановления создана: {result.Description}");
                return 0;
            }

            case "sfc":
                return await RunToolAsync(service.RunSfcAsync(), "SFC");

            case "dism":
                return await RunToolAsync(service.RunDismAsync(), "DISM");

            default:
                Console.Error.WriteLine($"Неизвестная подкоманда maintenance '{subcommand}'.");
                PrintUsage();
                return 2;
        }
    }

    private static async Task<int> RunToolAsync(Task<MaintenanceResult> task, string name)
    {
        Console.WriteLine($"Запуск {name}...");
        var result = await task;
        Console.WriteLine(
            $"{name}: код {result.ExitCode}, {result.Duration:mm\\:ss}. " +
            (result.Succeeded ? "Успешно." : "Есть ошибки."));

        if (!result.Succeeded)
        {
            Console.Error.WriteLine(result.Error);
        }

        return result.Succeeded ? 0 : 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  winhello maintenance status");
        Console.WriteLine("  winhello maintenance restore [--description \"text\"]");
        Console.WriteLine("  winhello maintenance sfc");
        Console.WriteLine("  winhello maintenance dism");
    }
}
