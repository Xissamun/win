namespace WinHello.Core.Git;

/// <summary>Result of a git invocation.</summary>
public sealed record GitResult(bool Succeeded, string Output, string Error)
{
    public static GitResult Ok(string output) => new(true, output, string.Empty);

    public static GitResult Fail(string error) => new(false, string.Empty, error);
}

/// <summary>Branch and working-tree state of a repository.</summary>
public sealed record GitStatus(
    bool IsRepository,
    string? Branch,
    IReadOnlyList<string> ChangedFiles,
    string? Error = null)
{
    public static GitStatus NotRepository(string? error = null) =>
        new(false, null, Array.Empty<string>(), error);

    public bool HasChanges => ChangedFiles.Count > 0;
}

/// <summary>Thin abstraction over the git command line.</summary>
public interface IGitService
{
    Task<GitStatus> GetStatusAsync(string workingDirectory, CancellationToken cancellationToken = default);

    Task<GitResult> CommitAsync(
        string workingDirectory,
        string message,
        CancellationToken cancellationToken = default);

    Task<GitResult> PushAsync(string workingDirectory, CancellationToken cancellationToken = default);

    Task<GitResult> PullAsync(string workingDirectory, CancellationToken cancellationToken = default);
}
