using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using WinHello.Core.Abstractions;
using WinHello.Core.Software;

namespace WinHello.Infrastructure.Software;

/// <summary>Resolves release assets through the GitHub API and downloads them.</summary>
public sealed class GithubReleaseService : IGithubReleaseService
{
    private static readonly HttpClient Client = CreateClient();

    private readonly IAppLogger _logger;

    public GithubReleaseService(IAppLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<GithubAsset?> FindLatestAssetAsync(
        GithubPackage package,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);

        using var response = await Client.GetAsync(
            $"https://api.github.com/repos/{package.Repo}/releases/latest",
            cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            _logger.Warning(
                $"GitHub API вернул {(int)response.StatusCode} для {package.Repo}.");
            return null;
        }

        await using var stream = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);

        using var document = await JsonDocument
            .ParseAsync(stream, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (!document.RootElement.TryGetProperty("assets", out var assets) ||
            assets.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var regex = new Regex(
            package.AssetPattern,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        foreach (var asset in assets.EnumerateArray())
        {
            var name = asset.GetProperty("name").GetString();
            if (name is null || !regex.IsMatch(name))
            {
                continue;
            }

            var url = asset.GetProperty("browser_download_url").GetString();
            if (url is null)
            {
                continue;
            }

            var size = asset.TryGetProperty("size", out var sizeElement)
                ? sizeElement.GetInt64()
                : 0;

            return new GithubAsset(name, url, size);
        }

        _logger.Warning($"В релизе {package.Repo} нет файла по шаблону '{package.AssetPattern}'.");
        return null;
    }

    public async Task<GithubDownload> DownloadAsync(
        GithubPackage package,
        string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);

        var asset = await FindLatestAssetAsync(package, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            return GithubDownload.Fail("Подходящий файл в последнем релизе не найден.");
        }

        Directory.CreateDirectory(destinationDirectory);
        var target = Path.Combine(destinationDirectory, Sanitize(asset.Name));
        var temporary = target + ".download";

        try
        {
            _logger.Info($"Скачивание {asset.Name} ({asset.Size} байт).");

            using var response = await Client.GetAsync(
                asset.DownloadUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            await using (var source = await response.Content
                .ReadAsStreamAsync(cancellationToken)
                .ConfigureAwait(false))
            await using (var destination = new FileStream(
                temporary,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
            }

            if (!string.IsNullOrWhiteSpace(package.Sha256))
            {
                var actual = await ComputeHashAsync(temporary, cancellationToken).ConfigureAwait(false);
                if (!string.Equals(actual, package.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(temporary);
                    return GithubDownload.Fail(
                        $"SHA256 не совпал: ожидалось {package.Sha256}, получено {actual}.");
                }
            }

            File.Move(temporary, target, overwrite: true);
            var size = new FileInfo(target).Length;
            return new GithubDownload(true, target, size, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }

            return GithubDownload.Fail(ex.Message);
        }
    }

    private static async Task<string> ComputeHashAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexStringLower(hash);
    }

    private static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars);
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(10),
        };

        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("WinHello", "0.1"));
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}
