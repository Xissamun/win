using WinHello.Core.Abstractions;

namespace WinHello.Infrastructure.Logging;

/// <summary>Writes colorized log lines to the console. Intended for the CLI.</summary>
public sealed class ConsoleLogSink : ILogSink
{
    private readonly object _gate = new();

    public void Write(LogEntry entry)
    {
        lock (_gate)
        {
            var original = Console.ForegroundColor;
            try
            {
                Console.ForegroundColor = entry.Level switch
                {
                    LogLevel.Warning => ConsoleColor.Yellow,
                    LogLevel.Error => ConsoleColor.Red,
                    LogLevel.Debug => ConsoleColor.DarkGray,
                    _ => original,
                };

                Console.WriteLine($"[{entry.Timestamp:HH:mm:ss}] {entry.Level,-7} {entry.Message}");
                if (entry.Exception is not null)
                {
                    Console.WriteLine(entry.Exception);
                }
            }
            finally
            {
                Console.ForegroundColor = original;
            }
        }
    }
}
