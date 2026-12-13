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
        Console.WriteLine("Default data files are searched in data/ upwards from the executable.");
        return 0;
    }
}
