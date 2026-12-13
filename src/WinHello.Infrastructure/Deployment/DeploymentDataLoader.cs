using System.Text.Json;
using WinHello.Core.Deployment;
using WinHello.Core.Json;
using WinHello.Core.Software;

namespace WinHello.Infrastructure.Deployment;

/// <summary>Loads every declarative deployment document from the data directory.</summary>
public sealed class DeploymentDataLoader
{
    public ManifestDocument LoadManifest(string path) => Load<ManifestDocument>(path);

    public WingetDocument LoadWinget(string path) => Load<WingetDocument>(path);

    public GithubDocument LoadGithub(string path) => Load<GithubDocument>(path);

    public ManualDocument LoadManual(string path) => Load<ManualDocument>(path);

    public T Load<T>(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<T>(stream, JsonDefaults.Options)
            ?? throw new InvalidDataException($"Файл '{path}' пуст или содержит некорректный JSON.");
    }
}
