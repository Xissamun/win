using WinHello.Core.Abstractions;

namespace WinHello.Tests.Support;

/// <summary>No-op logger that records messages for assertions.</summary>
internal sealed class RecordingLogger : IAppLogger
{
    public List<string> Messages { get; } = new();

    public List<Exception> Exceptions { get; } = new();

    public void Debug(string message) => Messages.Add($"debug: {message}");

    public void Info(string message) => Messages.Add($"info: {message}");

    public void Warning(string message) => Messages.Add($"warning: {message}");

    public void Error(string message, Exception? exception = null)
    {
        Messages.Add($"error: {message}");
        if (exception is not null)
        {
            Exceptions.Add(exception);
        }
    }
}

/// <summary>Process controller that never touches real processes.</summary>
internal sealed class FakeProcessController : WinHello.Core.Deployment.IProcessController
{
    public List<string> Running { get; } = new();

    public List<string> Closed { get; } = new();

    public IReadOnlyList<string> FindRunning(IReadOnlyList<string> processNames)
    {
        Running.Clear();
        Running.AddRange(processNames.Where(name => !string.IsNullOrWhiteSpace(name)));
        return Running;
    }

    public int Close(IReadOnlyList<string> processNames)
    {
        Closed.AddRange(processNames);
        return processNames.Count;
    }
}
