using WinHello.Core.Abstractions;
using WinHello.Core.Git;

namespace WinHello.Infrastructure.Git;

/// <summary>Runs the git command line for a repository working directory.</summary>
public sealed class GitService : IGitService
{
    private readonly IProcessRunner _runner;

    public GitService(IProcessRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public async Task<GitStatus> GetStatusAsync(
        string workingDirectory,
        CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(workingDirectory, new[] { "status", "--porcelain=v1", "--branch" }, cancellationToken)
            .ConfigureAwait(false);

        if (!result.Succeeded)
        {
            return GitStatus.NotRepository(result.Error);
        }

        var lines = result.Output.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries);

        string? branch = null;
        var files = new List<string>();

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd();
            if (line.StartsWith("##", StringComparison.Ordinal))
            {
                branch = line[2..].Trim().Split("...")[0].Trim();
            }
            else if (line.Length > 3)
            {
                files.Add(line[3..].Trim());
            }
        }

        return new GitStatus(true, branch, files);
    }

    public async Task<GitResult> CommitAsync(
        string workingDirectory,
        string message,
        CancellationToken cancellationToken = default)
    {
        var add = await RunAsync(workingDirectory, new[] { "add", "-A" }, cancellationToken)
            .ConfigureAwait(false);
        if (!add.Succeeded)
        {
            return add;
        }

        return await RunAsync(workingDirectory, new[] { "commit", "-m", message }, cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<GitResult> PushAsync(string workingDirectory, CancellationToken cancellationToken = default) =>
        RunAsync(workingDirectory, new[] { "push" }, cancellationToken);

    public Task<GitResult> PullAsync(string workingDirectory, CancellationToken cancellationToken = default) =>
        RunAsync(workingDirectory, new[] { "pull", "--ff-only" }, cancellationToken);

    private async Task<GitResult> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _runner.RunAsync(
                new ProcessRequest
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    Timeout = TimeSpan.FromMinutes(5),
                },
                cancellationToken).ConfigureAwait(false);

            return new GitResult(result.Succeeded, result.StandardOutput.Trim(), result.StandardError.Trim());
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return GitResult.Fail($"git недоступен: {ex.Message}");
        }
    }
}
