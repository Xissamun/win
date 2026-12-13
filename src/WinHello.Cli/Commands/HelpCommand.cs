namespace WinHello.Cli.Commands;

internal static class HelpCommand
{
    public static int Run()
    {
        Console.WriteLine("WinHello CLI");
        Console.WriteLine();
        Console.WriteLine("Usage: winhello <command> [options]");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  help                 Show this help.");
        Console.WriteLine("  version              Print the application version.");
        Console.WriteLine("  doctor               Environment diagnostics.");
        Console.WriteLine();
        Console.WriteLine("Tweaks:");
        Console.WriteLine("  tweaks list     [--profile common|desktop|laptop] [--file path]");
        Console.WriteLine("  tweaks plan     [--profile common|desktop|laptop] [--file path]");
        Console.WriteLine("  tweaks apply    [--profile common|desktop|laptop] [--file path] [--dry-run]");
        Console.WriteLine("  tweaks revert");
        Console.WriteLine("  tweaks validate [--file path]");
        Console.WriteLine();
        Console.WriteLine("Security:");
        Console.WriteLine("  security status");
        Console.WriteLine("  security plan     [--asr path] [--defender path] [--exploit path]");
        Console.WriteLine("  security apply    [--dry-run] [--asr path] [--defender path] [--exploit path]");
        Console.WriteLine("  security verify   [--asr path] [--defender path] [--exploit path]");
        Console.WriteLine("  security revert");
        Console.WriteLine("  asr list          [--file path]");
        Console.WriteLine("  asr validate      [--file path]");
        Console.WriteLine("  defender show     [--file path]");
        Console.WriteLine();
        Console.WriteLine("Configs:");
        Console.WriteLine("  configs list      [--profile ...] [--file path]");
        Console.WriteLine("  configs validate  [--file path]");
        Console.WriteLine("  configs plan      [--profile ...] [--root configs]");
        Console.WriteLine("  configs apply     [--profile ...] [--root configs] [--dry-run]");
        Console.WriteLine("  configs backup    [--profile ...] [--root configs] [--dry-run]");
        Console.WriteLine("  configs add       --source file [--target path] [--id id] [--strategy ...]");
        Console.WriteLine("  configs sync      [--profile ...] [--root configs] [--message text]");
        Console.WriteLine();
        Console.WriteLine("Git:");
        Console.WriteLine("  git status | commit --message text | push | pull   [--root path]");
        Console.WriteLine();
        Console.WriteLine("Software:");
        Console.WriteLine("  software list | validate | installed | upgrades | upgrade");
        Console.WriteLine("  software install (--id id | --all) [--profile ...]");
        Console.WriteLine("  software export --path file");
        Console.WriteLine("  software github | download --id id | manual");
        Console.WriteLine();
        Console.WriteLine("Maintenance:");
        Console.WriteLine("  maintenance status | restore [--description text] | sfc | dism");
        Console.WriteLine();
        Console.WriteLine("Default data files are searched in data/ upwards from the executable.");
        return 0;
    }
}
