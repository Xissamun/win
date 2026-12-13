using System.Text.Json;
using WinHello.Core.Deployment;
using WinHello.Core.Json;

namespace WinHello.Infrastructure.Deployment;

/// <summary>
/// Adds an existing system file to the managed set: copies it into
/// <c>configs/&lt;id&gt;/</c> (unless it already lives there) and appends an
/// entry to <c>manifest.json</c>.
/// </summary>
public sealed class ConfigCatalogService : IConfigCatalogService
{
    private static readonly JsonSerializerOptions WriteOptions = JsonDefaults.Create();

    private readonly DeploymentDataLoader _loader;

    public ConfigCatalogService(DeploymentDataLoader loader)
    {
        _loader = loader ?? throw new ArgumentNullException(nameof(loader));
    }

    public ConfigCatalogAddResult Add(
        ConfigCatalogAddRequest request,
        string configsRoot,
        string manifestPath)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(configsRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestPath);

        string? copiedFile = null;

        try
        {
            var source = Path.GetFullPath(request.SourcePath);
            if (!File.Exists(source))
            {
                return Fail($"Файл не найден: {source}");
            }

            var configs = Path.GetFullPath(configsRoot);
            Directory.CreateDirectory(configs);

            var manifest = _loader.LoadManifest(manifestPath);
            var id = ResolveId(request.Id, source, manifest);
            var relativeSource = ResolveSource(source, configs, id, manifest, out copiedFile);

            var targetRaw = string.IsNullOrWhiteSpace(request.TargetPath)
                ? source
                : request.TargetPath;
            var targetExpanded = Environment.ExpandEnvironmentVariables(
                targetRaw.Replace("%DOCUMENTS%", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), StringComparison.OrdinalIgnoreCase));

            if (!Path.IsPathRooted(targetExpanded))
            {
                return Fail($"Целевой путь должен быть абсолютным: {targetRaw}");
            }

            var target = PortablePaths.ToTokenized(targetExpanded);
            var entry = new ConfigFileEntry
            {
                Id = id,
                Source = relativeSource,
                Target = target,
                Processes = request.Processes.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray(),
                Strategy = request.Strategy,
                Tags = request.Tags,
            };

            var files = manifest.Files.ToList();
            files.Add(entry);

            var updated = new ManifestDocument
            {
                SchemaVersion = manifest.SchemaVersion,
                Files = files,
            };

            var errors = ConfigManifestValidator.Validate(updated);
            if (errors.Count > 0)
            {
                return Fail(string.Join("; ", errors));
            }

            WriteManifest(manifestPath, updated);

            return new ConfigCatalogAddResult(true, id, relativeSource, target, null);
        }
        catch (Exception ex)
        {
            if (copiedFile is not null)
            {
                TryDelete(copiedFile);
            }

            return Fail(ex.Message);
        }
    }

    private static string ResolveId(string? requested, string source, ManifestDocument manifest)
    {
        var candidate = string.IsNullOrWhiteSpace(requested)
            ? Path.GetFileNameWithoutExtension(source)
            : requested.Trim();

        candidate = new string(candidate
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.' ? ch : '-')
            .ToArray()).Trim('-', '.', '_');

        if (string.IsNullOrWhiteSpace(candidate))
        {
            candidate = "config";
        }

        var unique = candidate;
        for (var i = 2; manifest.Files.Any(
                 entry => string.Equals(entry.Id, unique, StringComparison.OrdinalIgnoreCase)); i++)
        {
            unique = $"{candidate}-{i}";
        }

        return unique;
    }

    private static string ResolveSource(
        string source,
        string configs,
        string id,
        ManifestDocument manifest,
        out string? copiedFile)
    {
        copiedFile = null;

        var normalizedConfigs = configs.TrimEnd(Path.DirectorySeparatorChar);
        if (source.StartsWith(normalizedConfigs + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetRelativePath(configs, source).Replace('\\', '/');
        }

        var relative = $"{id}/{Path.GetFileName(source)}";
        var destination = Path.Combine(configs, id, Path.GetFileName(source));

        if (manifest.Files.Any(entry =>
                string.Equals(entry.Source.Replace('\\', '/'), relative, StringComparison.OrdinalIgnoreCase)))
        {
            relative = $"{id}/{Path.GetFileNameWithoutExtension(source)}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(source)}";
            destination = Path.Combine(configs, id, Path.GetFileName(relative));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(source, destination, overwrite: true);
        copiedFile = destination;
        return relative;
    }

    private static void WriteManifest(string manifestPath, ManifestDocument manifest)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(manifestPath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = manifestPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(manifest, WriteOptions));
        File.Move(temporary, manifestPath, overwrite: true);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Оставляем файл: он не попал в манифест и не будет применяться.
        }
    }

    private static ConfigCatalogAddResult Fail(string error) =>
        new(false, null, null, null, error);
}
