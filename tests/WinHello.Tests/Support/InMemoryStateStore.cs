using WinHello.Core.Abstractions;

namespace WinHello.Tests.Support;

/// <summary>Minimal in-memory <see cref="IStateStore"/> for tests.</summary>
internal sealed class InMemoryStateStore : IStateStore
{
    private readonly Dictionary<string, object> _values = new(StringComparer.Ordinal);

    public Task<T?> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_values.TryGetValue(key, out var value) && value is T typed ? typed : default(T?));

    public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        _values[key] = value!;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_values.Remove(key));
}
