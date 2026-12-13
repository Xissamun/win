using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Git;
using WinHello.Infrastructure.Locations;

namespace WinHello.Cli.Commands;

internal static class GitCommand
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
        var workingDirectory = WorkspaceLocator.FindRepositoryRoot(CommandLine.GetValue(options, "root"));
        var git = provider.GetRequiredService<IGitService>();

        switch (subcommand)
        {
            case "status":
            {
                var status = await git.GetStatusAsync(workingDirectory);
                if (!status.IsRepository)
                {
                    Console.Error.WriteLine(status.Error ?? "Не git-репозиторий.");
                    return 1;
                }

                Console.WriteLine($"Репозиторий: {workingDirectory}");
                Console.WriteLine($"Ветка      : {status.Branch ?? "(detached)"}");
                Console.WriteLine($"Изменений  : {status.ChangedFiles.Count}");
                foreach (var file in status.ChangedFiles)
                {
                    Console.WriteLine($"  {file}");
                }

                return 0;
            }

            case "commit":
            {
                var message = CommandLine.GetValue(options, "message");
                if (string.IsNullOrWhiteSpace(message))
                {
                    Console.Error.WriteLine("Укажите --message \"текст коммита\".");
                    return 2;
                }

                var result = await git.CommitAsync(workingDirectory, message);
                Console.WriteLine(result.Succeeded ? result.Output : result.Error);
                return result.Succeeded ? 0 : 1;
            }

            case "push":
            {
                var result = await git.PushAsync(workingDirectory);
                Console.WriteLine(result.Succeeded ? result.Output : result.Error);
                return result.Succeeded ? 0 : 1;
            }

            case "pull":
            {
                var result = await git.PullAsync(workingDirectory);
                Console.WriteLine(result.Succeeded ? result.Output : result.Error);
                return result.Succeeded ? 0 : 1;
            }

            default:
                Console.Error.WriteLine($"Неизвестная подкоманда git '{subcommand}'.");
                PrintUsage();
                return 2;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  winhello git status [--root path]");
        Console.WriteLine("  winhello git commit --message \"text\" [--root path]");
        Console.WriteLine("  winhello git push   [--root path]");
        Console.WriteLine("  winhello git pull   [--root path]");
    }
}
