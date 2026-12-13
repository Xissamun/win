using WinHello.Core.Abstractions;

namespace WinHello.Infrastructure.Logging;

/// <summary>
/// Fans a log record out to every registered <see cref="ILogSink"/>.
/// A failing sink is isolated and never breaks logging for the others.
/// </summary>
public sealed class AppLogger : IAppLogger
{
    private readonly IReadOnlyList<ILogSink> _sinks;
    private readonly object _gate = new();

    public AppLogger(IEnumerable<ILogSink> sinks)
    {
        ArgumentNullException.ThrowIfNull(sinks);
        _sinks = sinks.ToArray();
    }

    public void Debug(string message) => Write(LogLevel.Debug, message, null);

    public void Info(string message) => Write(LogLevel.Info, message, null);

    public void Warning(string message) => Write(LogLevel.Warning, message, null);

    public void Error(string message, Exception? exception = null) => Write(LogLevel.Error, message, exception);

    private void Write(LogLevel level, string message, Exception? exception)
    {
        var entry = new LogEntry(DateTimeOffset.Now, level, message, exception?.GetType().Name, exception);

        lock (_gate)
        {
            foreach (var sink in _sinks)
            {
                try
                {
                    sink.Write(entry);
                }
                catch
                {
                    // Logging must never throw or mask the original failure.
                }
            }
        }
    }
}
