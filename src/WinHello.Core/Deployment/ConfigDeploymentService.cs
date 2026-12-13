using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WinHello.Core.Abstractions;
using WinHello.Core.Models;

namespace WinHello.Core.Deployment;

/// <summary>
/// Applies managed configuration files from the repository into the user profile.
/// Every overwritten target is backed up first; processes named by the manifest are
/// closed before their files are replaced.
/// </summary>
public sealed class ConfigDeploymentService : IConfigDeploymentService
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IFileHasher _hasher;
    private readonly IPathResolver _paths;
    private readonly IProcessController _processes;
    private readonly IAppPaths _appPaths;
    private readonly IAppLogger _logger;

    public ConfigDeploymentService(
        IFileHasher hasher,
        IPathResolver paths,
        IProcessController processes,
        IAppPaths appPaths,
        IAppLogger logger)
    {
        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        _processes = processes ?? throw new ArgumentNullException(nameof(processes));
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ConfigPlan> PlanAsync(
        ManifestDocument manifest,
        string configsRoot,
        DeviceProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentException.ThrowIfNullOrWhiteSpace(configsRoot);

        EnsureValid(manifest);

        var items = new List<ConfigPlanItem>();
        foreach (var entry in manifest.ForProfile(profile))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourcePath = _paths.Combine(configsRoot, entry.Source);
            var targetPath = _paths.Expand(entry.Target);

            try
            {
                var sourceHash = await _hasher.TryComputeHashAsync(sourcePath, cancellationToken)
                    .ConfigureAwait(false);
                if (sourceHash is null)
                {
                    items.Add(new ConfigPlanItem(
                        entry, sourcePath, targetPath, ConfigSyncStatus.MissingSource, null, null));
                    continue;
                }

                var targetHash = await _hasher.TryComputeHashAsync(targetPath, cancellationToken)
                    .ConfigureAwait(false);

                var status = targetHash is null
                    ? ConfigSyncStatus.New
                    : string.Equals(sourceHash, targetHash, StringComparison.OrdinalIgnoreCase)
                        ? ConfigSyncStatus.Unchanged
                        : ConfigSyncStatus.Modified;

                items.Add(new ConfigPlanItem(
                    entry, sourcePath, targetPath, status, sourceHash, targetHash));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                items.Add(new ConfigPlanItem(
                    entry, sourcePath, targetPath, ConfigSyncStatus.Error, null, null, ex.Message));
            }
        }

        return new ConfigPlan(items, configsRoot);
    }

    public async Task<ConfigApplyResult> ApplyAsync(
        ConfigPlan plan,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var results = new List<ConfigApplyItem>();
        var backupRoot = Path.Combine(
            _appPaths.RootDirectory,
            "backups",
            "configs",
            DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss"));

        foreach (var item in plan.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (item.Status is not (ConfigSyncStatus.New or ConfigSyncStatus.Modified))
            {
                results.Add(new ConfigApplyItem(
                    item.Entry,
                    item.TargetPath,
                    item.Status,
                    false,
                    null,
                    item.Error));
                continue;
            }

            try
            {
                CloseProcesses(item.Entry);

                string? backupPath = null;
                if (File.Exists(item.TargetPath))
                {
                    backupPath = CreateBackup(item.TargetPath, backupRoot);
                    _logger.Info($"Резервная копия: {backupPath}");
                }

                var directory = Path.GetDirectoryName(item.TargetPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await WriteAsync(item, cancellationToken).ConfigureAwait(false);

                _logger.Info($"Конфиг применён: {item.Entry.Id} -> {item.TargetPath}");
                results.Add(new ConfigApplyItem(
                    item.Entry,
                    item.TargetPath,
                    item.Status,
                    backupPath is not null,
                    backupPath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                _logger.Error($"Не удалось применить конфиг {item.Entry.Id}.", ex);
                results.Add(new ConfigApplyItem(
                    item.Entry,
                    item.TargetPath,
                    ConfigSyncStatus.Error,
                    false,
                    null,
                    ex.Message));
            }
        }

        return new ConfigApplyResult(results);
    }

    private async Task WriteAsync(ConfigPlanItem item, CancellationToken cancellationToken)
    {
        switch (item.Entry.Strategy)
        {
            case ConfigApplyStrategy.Overwrite:
                File.Copy(item.SourcePath, item.TargetPath, overwrite: true);
                break;

            case ConfigApplyStrategy.JsonMerge:
                await MergeJsonAsync(item.SourcePath, item.TargetPath, cancellationToken)
                    .ConfigureAwait(false);
                break;

            case ConfigApplyStrategy.TextAppend:
                var addition = await File.ReadAllTextAsync(item.SourcePath, cancellationToken)
                    .ConfigureAwait(false);
                var current = File.Exists(item.TargetPath)
                    ? await File.ReadAllTextAsync(item.TargetPath, cancellationToken).ConfigureAwait(false)
                    : string.Empty;

                if (current.Contains(addition.Trim(), StringComparison.Ordinal))
                {
                    return;
                }

                var separator = current.Length == 0 || current.EndsWith('\n') ? string.Empty : Environment.NewLine;
                await File.WriteAllTextAsync(
                        item.TargetPath,
                        current + separator + addition,
                        Utf8NoBom,
                        cancellationToken)
                    .ConfigureAwait(false);
                break;

            default:
                throw new InvalidOperationException($"Unknown strategy '{item.Entry.Strategy}'.");
        }
    }

    private static async Task MergeJsonAsync(
        string sourcePath,
        string targetPath,
        CancellationToken cancellationToken)
    {
        var sourceText = await File.ReadAllTextAsync(sourcePath, cancellationToken).ConfigureAwait(false);
        var source = JsonNode.Parse(sourceText)
            ?? throw new JsonException($"Source JSON '{sourcePath}' is empty.");

        if (!File.Exists(targetPath))
        {
            await File.WriteAllTextAsync(targetPath, source.ToJsonString(JsonOptions), Utf8NoBom, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        var targetText = await File.ReadAllTextAsync(targetPath, cancellationToken).ConfigureAwait(false);
        JsonNode? target;
        try
        {
            target = JsonNode.Parse(targetText);
        }
        catch (JsonException)
        {
            target = null;
        }

        if (target is not JsonObject targetObject || source is not JsonObject sourceObject)
        {
            await File.WriteAllTextAsync(targetPath, source.ToJsonString(JsonOptions), Utf8NoBom, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        Merge(targetObject, sourceObject);
        await File.WriteAllTextAsync(targetPath, targetObject.ToJsonString(JsonOptions), Utf8NoBom, cancellationToken)
            .ConfigureAwait(false);
    }

    private static void Merge(JsonObject target, JsonObject source)
    {
        foreach (var pair in source)
        {
            if (pair.Value is JsonObject sourceChild && target[pair.Key] is JsonObject targetChild)
            {
                Merge(targetChild, sourceChild);
            }
            else
            {
                target[pair.Key] = pair.Value?.DeepClone();
            }
        }
    }

    private string CreateBackup(string targetPath, string backupRoot)
    {
        var flattened = targetPath
            .Replace(':', '_')
            .Replace('\\', '_')
            .Replace('/', '_');

        var path = Path.Combine(backupRoot, flattened);
        Directory.CreateDirectory(backupRoot);
        File.Copy(targetPath, path, overwrite: true);
        return path;
    }

    private void CloseProcesses(ConfigFileEntry entry)
    {
        if (entry.Processes.Count == 0)
        {
            return;
        }

        var running = _processes.FindRunning(entry.Processes);
        if (running.Count == 0)
        {
            return;
        }

        _logger.Warning($"Закрываю процессы перед записью {entry.Id}: {string.Join(", ", running)}");
        _processes.Close(running);
    }

    private static void EnsureValid(ManifestDocument manifest)
    {
        var errors = ConfigManifestValidator.Validate(manifest);
        if (errors.Count > 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };
}
