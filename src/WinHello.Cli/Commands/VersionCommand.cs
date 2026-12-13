using System.Reflection;

namespace WinHello.Cli.Commands;

internal static class VersionCommand
{
    public static int Run()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
        Console.WriteLine($"WinHello {version}");
        return 0;
    }
}
