using System.Text.Json;
using WinHello.Core.Abstractions;
using WinHello.Core.Json;

namespace WinHello.Infrastructure.State;

/// <summary>
/// File-based state store: one JSON document per key under the state directory.
/// Writes go through a temporary file and an atomic move to avoid torn files.
/// </summary>
public sealed class JsonStateStore : IStateStore
{
    private readonly string _directory;

    public JsonStateStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public async Task<T?> ReadAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(key);
        if (!File.Exists(path))
        {
            return default;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer
            .DeserializeAsync<T>(stream, JsonDefaults.Options, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(key);
        var temporaryPath = path + ".tmp";

        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer
                .SerializeAsync(stream, value, JsonDefaults.Options, cancellationToken)
                .ConfigureAwait(false);
        }

        File.Move(temporaryPath, path, overwrite: true);
    }

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult(false);
        }

        File.Delete(path);
        return Task.FromResult(true);
    }

    /// <summary>Turns a flat key into a safe file name, rejecting traversal attempts.</summary>
    private string ResolvePath(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var characters = key
            .Select(static c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_')
            .ToArray();

        var safeKey = new string(characters).Replace("..", "_", StringComparison.Ordinal);
        return Path.Combine(_directory, safeKey + ".json");
    }
}
