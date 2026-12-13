using System.Text.Json;
using WinHello.Core.Abstractions;
using WinHello.Core.Software;

namespace WinHello.Infrastructure.Software;

/// <summary>Winget operations. Output is returned to the caller for the in-app console.</summary>
public sealed class WingetService : ISoftwareService
{
    private readonly IProcessRunner _runner;

    public WingetService(IProcessRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public async Task<bool> IsWingetAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _runner.RunAsync(
                new ProcessRequest
                {
                    FileName = "winget",
                    Arguments = new[] { "--version" },
                    Timeout = TimeSpan.FromSeconds(20),
                },
                cancellationToken).ConfigureAwait(false);

            return result.Succeeded;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<InstalledPackage>> ListInstalledAsync(
        CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"winhello-winget-{Guid.NewGuid():N}.json");

        try
        {
            var export = await RunAsync(
                new[]
                {
                    "export", "-o", path, "--include-versions",
                    "--accept-source-agreements", "--disable-interactivity",
                },
                null,
                cancellationToken).ConfigureAwait(false);

            if (!export.Succeeded || !File.Exists(path))
            {
                return Array.Empty<InstalledPackage>();
            }

            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            return ParseExport(json);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    public async Task<IReadOnlyList<InstalledPackage>> ListUpgradesAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(
            new[]
            {
                "upgrade", "--include-unknown",
                "--accept-source-agreements", "--disable-interactivity",
            },
            null,
            cancellationToken).ConfigureAwait(false);

        return result.Succeeded ? ParseUpgradeTable(result.Output) : Array.Empty<InstalledPackage>();
    }

    public Task<SoftwareOperationResult> InstallAsync(
        WingetPackage package,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);

        var arguments = new List<string>
        {
            "install", "--id", package.Id, "--exact",
            "--source", package.Source,
            "--accept-package-agreements", "--accept-source-agreements",
            "--disable-interactivity",
        };

        if (!string.IsNullOrWhiteSpace(package.Scope))
        {
            arguments.Add("--scope");
            arguments.Add(package.Scope);
        }

        return RunAsync(arguments, onOutput, cancellationToken);
    }

    public Task<SoftwareOperationResult> UpgradeAllAsync(
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default) =>
        RunAsync(
            new[]
            {
                "upgrade", "--all", "--include-unknown",
                "--accept-source-agreements", "--accept-package-agreements",
                "--disable-interactivity",
            },
            onOutput,
            cancellationToken);

    public Task<SoftwareOperationResult> ExportAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return RunAsync(
            new[] { "export", "-o", path, "--include-versions", "--accept-source-agreements" },
            null,
            cancellationToken);
    }

    private async Task<SoftwareOperationResult> RunAsync(
        IReadOnlyList<string> arguments,
        Action<string>? onOutput,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _runner.RunAsync(
                new ProcessRequest
                {
                    FileName = "winget",
                    Arguments = arguments,
                    OnStandardOutput = onOutput,
                    OnStandardError = onOutput,
                    Timeout = TimeSpan.FromMinutes(60),
                },
                cancellationToken).ConfigureAwait(false);

            return new SoftwareOperationResult(
                result.Succeeded,
                result.StandardOutput.Trim(),
                result.StandardError.Trim(),
                result.ExitCode);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return new SoftwareOperationResult(false, string.Empty, ex.Message, -1);
        }
    }

    private static IReadOnlyList<InstalledPackage> ParseExport(string json)
    {
        var packages = new List<InstalledPackage>();
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("Sources", out var sources) ||
                sources.ValueKind != JsonValueKind.Array)
            {
                return packages;
            }

            foreach (var source in sources.EnumerateArray())
            {
                if (!source.TryGetProperty("Packages", out var items) ||
                    items.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var item in items.EnumerateArray())
                {
                    var id = GetString(item, "PackageIdentifier");
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    var version = GetString(item, "Version") ?? string.Empty;
                    packages.Add(new InstalledPackage(id, id, version, string.Empty));
                }
            }
        }
        catch (JsonException)
        {
            // A malformed export yields an empty list rather than a crash.
        }

        return packages;
    }

    private static IReadOnlyList<InstalledPackage> ParseUpgradeTable(string output)
    {
        var packages = new List<InstalledPackage>();
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (line.Length == 0 ||
                line.Contains("---", StringComparison.Ordinal) ||
                line.Contains("upgrades available", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("обновлен", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var columns = System.Text.RegularExpressions.Regex.Split(line.Trim(), @"\s{2,}");
            if (columns.Length < 4)
            {
                continue;
            }

            var id = columns[1].Trim();
            if (id.Contains(' ', StringComparison.Ordinal) || !id.Contains('.', StringComparison.Ordinal))
            {
                continue;
            }

            packages.Add(new InstalledPackage(id, columns[0].Trim(), columns[2].Trim(), columns[3].Trim()));
        }

        return packages;
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
