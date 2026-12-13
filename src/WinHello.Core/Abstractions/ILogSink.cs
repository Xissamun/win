namespace WinHello.Core.Abstractions;

/// <summary>
/// A destination for log records. Implementations must never throw: a failing sink
/// must not break the application or the other sinks.
/// </summary>
public interface ILogSink
{
    void Write(LogEntry entry);
}
