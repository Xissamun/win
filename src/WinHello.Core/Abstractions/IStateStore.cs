namespace WinHello.Core.Abstractions;

/// <summary>
/// Small key/value persistence used for local application state (applied tweaks,
/// deployment journal, cached data). Keys are flat identifiers, not paths.
/// </summary>
public interface IStateStore
{
    Task<T?> ReadAsync<T>(string key, CancellationToken cancellationToken = default);

    Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default);

    /// <returns><see langword="true"/> when an entry existed and was removed.</returns>
    Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default);
}
