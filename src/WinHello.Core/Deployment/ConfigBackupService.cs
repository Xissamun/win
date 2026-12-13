using WinHello.Core.Abstractions;
using WinHello.Core.Models;

namespace WinHello.Core.Deployment;

/// <summary>
/// Copies configuration files that changed in the system back into the repository.
/// The repository is the source of truth for the diff, so the service never writes
/// into the user profile.
/// </summary>
public sealed class ConfigBackupService : IConfigBackupService
{
    private readonly IFileHasher _hasher;
    private readonly IPathResolver _paths;
    private readonly IAppLogger _logger;

    public ConfigBackupService(IFileHasher hasher, IPathResolver paths, IAppLogger logger)
    {
        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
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

        var errors = ConfigManifestValidator.Validate(manifest);
        if (errors.Count > 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        }

        var items = new List<ConfigPlanItem>();
        foreach (var entry in manifest.ForProfile(profile))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var systemPath = _paths.Expand(entry.Target);
            var repositoryPath = _paths.Combine(configsRoot, entry.Source);

            try
            {
                var systemHash = await _hasher.TryComputeHashAsync(systemPath, cancellationToken)
                    .ConfigureAwait(false);
                if (systemHash is null)
                {
                    items.Add(new ConfigPlanItem(
                        entry,
                        systemPath,
                        repositoryPath,
                        ConfigSyncStatus.MissingSource,
                        null,
                        null));
                    continue;
                }

                var repositoryHash = await _hasher.TryComputeHashAsync(repositoryPath, cancellationToken)
                    .ConfigureAwait(false);

                var status = repositoryHash is null
                    ? ConfigSyncStatus.New
                    : string.Equals(systemHash, repositoryHash, StringComparison.OrdinalIgnoreCase)
                        ? ConfigSyncStatus.Unchanged
                        : ConfigSyncStatus.Modified;

                items.Add(new ConfigPlanItem(
                    entry, systemPath, repositoryPath, status, systemHash, repositoryHash));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                items.Add(new ConfigPlanItem(
                    entry,
                    systemPath,
                    repositoryPath,
                    ConfigSyncStatus.Error,
                    null,
                    null,
                    ex.Message));
            }
        }

        return new ConfigPlan(items, configsRoot);
    }

    public async Task<ConfigApplyResult> BackupAsync(
        ConfigPlan plan,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var results = new List<ConfigApplyItem>();

        foreach (var item in plan.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (item.Status is not (ConfigSyncStatus.New or ConfigSyncStatus.Modified))
            {
                results.Add(new ConfigApplyItem(
                    item.Entry, item.TargetPath, item.Status, false, null, item.Error));
                continue;
            }

            try
            {
                var directory = Path.GetDirectoryName(item.TargetPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.Copy(item.SourcePath, item.TargetPath, overwrite: true);
                _logger.Info($"Конфиг сохранён в репозиторий: {item.Entry.Id}");
                results.Add(new ConfigApplyItem(
                    item.Entry, item.TargetPath, item.Status, false, null));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Error($"Не удалось сохранить конфиг {item.Entry.Id}.", ex);
                results.Add(new ConfigApplyItem(
                    item.Entry, item.TargetPath, ConfigSyncStatus.Error, false, null, ex.Message));
            }
        }

        return new ConfigApplyResult(results);
    }
}
