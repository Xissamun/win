namespace WinHello.Core.Abstractions;

/// <summary>A single log record emitted by the application.</summary>
/// <param name="Timestamp">Local time at which the record was created.</param>
/// <param name="Level">Severity of the record.</param>
/// <param name="Message">Human-readable message.</param>
/// <param name="Category">Optional logical source (for example a module name).</param>
/// <param name="Exception">Optional exception attached to the record.</param>
public sealed record LogEntry(
    DateTimeOffset Timestamp,
    LogLevel Level,
    string Message,
    string? Category = null,
    Exception? Exception = null);
