using WinHello.Core.Abstractions;
using WinHello.Infrastructure.Processes;

namespace WinHello.Tests;

public sealed class ProcessRunnerTests
{
    [Fact]
    public async Task Captures_Standard_Output()
    {
        var runner = new ProcessRunner();

        var result = await runner.RunAsync(new ProcessRequest
        {
            FileName = "cmd.exe",
            Arguments = new[] { "/c", "echo", "hello" },
            Timeout = TimeSpan.FromSeconds(10),
        });

        Assert.True(result.Succeeded);
        Assert.Contains("hello", result.StandardOutput);
    }

    [Fact]
    public async Task Returns_NonZero_Exit_Code()
    {
        var runner = new ProcessRunner();

        var result = await runner.RunAsync(new ProcessRequest
        {
            FileName = "cmd.exe",
            Arguments = new[] { "/c", "exit", "3" },
            Timeout = TimeSpan.FromSeconds(10),
        });

        Assert.Equal(3, result.ExitCode);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Honors_Cancellation()
    {
        var runner = new ProcessRunner();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.RunAsync(
            new ProcessRequest
            {
                FileName = "cmd.exe",
                Arguments = new[] { "/c", "ping", "127.0.0.1", "-n", "10" },
            },
            cts.Token));
    }
}
