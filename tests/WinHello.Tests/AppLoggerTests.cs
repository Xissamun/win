using WinHello.Core.Abstractions;
using WinHello.Infrastructure.Logging;

namespace WinHello.Tests;

public sealed class AppLoggerTests
{
    [Fact]
    public void Fans_Out_To_All_Sinks()
    {
        var first = new CapturingSink();
        var second = new CapturingSink();
        var logger = new AppLogger(new ILogSink[] { first, second });

        logger.Warning("careful");

        Assert.Single(first.Entries);
        Assert.Single(second.Entries);
        Assert.Equal(LogLevel.Warning, first.Entries[0].Level);
        Assert.Equal("careful", first.Entries[0].Message);
    }

    [Fact]
    public void Failing_Sink_Does_Not_Block_Others()
    {
        var failing = new FailingSink();
        var capturing = new CapturingSink();
        var logger = new AppLogger(new ILogSink[] { failing, capturing });

        logger.Info("still works");

        Assert.Single(capturing.Entries);
    }

    private sealed class CapturingSink : ILogSink
    {
        public List<LogEntry> Entries { get; } = new();

        public void Write(LogEntry entry) => Entries.Add(entry);
    }

    private sealed class FailingSink : ILogSink
    {
        public void Write(LogEntry entry) => throw new InvalidOperationException("boom");
    }
}
