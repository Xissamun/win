using System.Security.Cryptography;
using WinHello.Core.Deployment;

namespace WinHello.Infrastructure.Deployment;

/// <summary>SHA256 hashing for managed configuration files.</summary>
public sealed class FileHasher : IFileHasher
{
    public async Task<string?> TryComputeHashAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite,
            bufferSize: 81920,
            useAsync: true);

        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexStringLower(hash);
    }
}
