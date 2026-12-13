namespace WinHello.Core.Software;

/// <summary>Metadata of a release asset downloaded from GitHub.</summary>
public sealed record GithubAsset(string Name, string DownloadUrl, long Size, string? Sha256 = null);

public sealed record GithubDownload(
    bool Succeeded,
    string? FilePath,
    long Size,
    string? Error)
{
    public static GithubDownload Fail(string error) => new(false, null, 0, error);
}

/// <summary>Resolves the latest release asset and downloads it into the cache.</summary>
public interface IGithubReleaseService
{
    Task<GithubAsset?> FindLatestAssetAsync(
        GithubPackage package,
        CancellationToken cancellationToken = default);

    Task<GithubDownload> DownloadAsync(
        GithubPackage package,
        string destinationDirectory,
        CancellationToken cancellationToken = default);
}

/// <summary>Opens a URL or a local file with the shell.</summary>
public interface ILinkLauncher
{
    void Open(string target);
}
