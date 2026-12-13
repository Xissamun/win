using WinHello.Core.Abstractions;

namespace WinHello.Tests.Support;

/// <summary>Process runner driven by a callback; never starts real processes.</summary>
internal sealed class FakeProcessRunner : IProcessRunner
{
    public List<ProcessRequest> Requests { get; } = new();

    public Func<ProcessRequest, ProcessResult> Handler { get; set; } =
        _ => new ProcessResult(0, string.Empty, string.Empty, TimeSpan.Zero);

    public Task<ProcessResult> RunAsync(
        ProcessRequest request,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(Handler(request));
    }
}
