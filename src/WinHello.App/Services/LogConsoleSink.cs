using WinHello.Core.Abstractions;

namespace WinHello.App.Services;

/// <summary>Publishes every log record to the in-app console.</summary>
public sealed class LogConsoleSink : ILogSink
{
    public event Action<LogEntry>? Written;

    public void Write(LogEntry entry)
    {
        try
        {
            Written?.Invoke(entry);
        }
        catch
        {
            // A broken UI must never break logging.
        }
    }
}
