using WinHello.Core.Abstractions;

namespace WinHello.Infrastructure.Logging;

/// <summary>Appends log records to a daily rolling file under the app log directory.</summary>
public sealed class FileLogSink : ILogSink, IDisposable
{
    private readonly string _directory;
    private readonly object _gate = new();
    private StreamWriter? _writer;
    private DateOnly _currentDay;

    public FileLogSink(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    public void Write(LogEntry entry)
    {
        lock (_gate)
        {
            var day = DateOnly.FromDateTime(entry.Timestamp.LocalDateTime);
            if (_writer is null || day != _currentDay)
            {
                _writer?.Dispose();
                _currentDay = day;
                var path = Path.Combine(_directory, $"winhello-{day:yyyyMMdd}.log");
                _writer = new StreamWriter(
                    new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read))
                {
                    AutoFlush = true,
                };
            }

            _writer.WriteLine($"{entry.Timestamp:O} [{entry.Level}] {entry.Message}");
            if (entry.Exception is not null)
            {
                _writer.WriteLine(entry.Exception);
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }
}
