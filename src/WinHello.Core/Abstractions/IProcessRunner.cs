namespace WinHello.Core.Abstractions;

/// <summary>Describes a process invocation, including optional streaming callbacks.</summary>
public sealed record ProcessRequest
{
    /// <summary>Executable to start (absolute path or a name resolved via PATH).</summary>
    public required string FileName { get; init; }

    /// <summary>Arguments passed as discrete items, so no manual quoting is required.</summary>
    public IReadOnlyList<string> Arguments { get; init; } = Array.Empty<string>();

    public string? WorkingDirectory { get; init; }

    public IReadOnlyDictionary<string, string>? Environment { get; init; }

    /// <summary>Optional hard limit. When exceeded the process tree is terminated.</summary>
    public TimeSpan? Timeout { get; init; }

    /// <summary>Invoked for every stdout line as it is produced.</summary>
    public Action<string>? OnStandardOutput { get; init; }

    /// <summary>Invoked for every stderr line as it is produced.</summary>
    public Action<string>? OnStandardError { get; init; }
}

/// <summary>Captured result of a finished process.</summary>
public sealed record ProcessResult(
    int ExitCode,
    string StandardOutput,
    string StandardError,
    TimeSpan Duration)
{
    public bool Succeeded => ExitCode == 0;
}

/// <summary>Runs external processes and captures their output.</summary>
public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken = default);
}
