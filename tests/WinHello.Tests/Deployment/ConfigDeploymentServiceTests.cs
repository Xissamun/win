using System.Text.Json.Nodes;
using WinHello.Core.Deployment;
using WinHello.Core.Models;
using WinHello.Infrastructure.Deployment;
using WinHello.Tests.Support;

namespace WinHello.Tests.Deployment;

public sealed class ConfigDeploymentServiceTests : IDisposable
{
    private readonly string _root;
    private readonly string _configs;
    private readonly string _system;
    private readonly FakeAppPaths _appPaths = new();
    private readonly RecordingLogger _logger = new();
    private readonly FakeProcessController _processes = new();
    private readonly ConfigDeploymentService _service;
    private readonly ConfigBackupService _backup;

    public ConfigDeploymentServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "winhello-deploy", Guid.NewGuid().ToString("N"));
        _configs = Path.Combine(_root, "configs");
        _system = Path.Combine(_root, "system");
        Directory.CreateDirectory(_configs);
        Directory.CreateDirectory(_system);

        var hasher = new FileHasher();
        var paths = new EnvironmentPathResolver();
        _service = new ConfigDeploymentService(hasher, paths, _processes, _appPaths, _logger);
        _backup = new ConfigBackupService(hasher, paths, _logger);
    }

    [Fact]
    public async Task Apply_Creates_New_File_Without_Backup()
    {
        var source = WriteSource("app/settings.json", "{\"a\":1}");
        var target = Path.Combine(_system, "app", "settings.json");
        var manifest = Manifest(Entry("app", "app/settings.json", target));

        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);
        Assert.Equal(ConfigSyncStatus.New, plan.Items.Single().Status);
        Assert.True(plan.HasChanges);

        var result = await _service.ApplyAsync(plan);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Created);
        Assert.Equal("{\"a\":1}", await File.ReadAllTextAsync(target));
        Assert.False(result.Items.Single().BackedUp);
        Assert.True(File.Exists(source));
    }

    [Fact]
    public async Task Apply_Backs_Up_Modified_File()
    {
        WriteSource("app/settings.json", "new");
        var target = Path.Combine(_system, "app", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        await File.WriteAllTextAsync(target, "old");

        var manifest = Manifest(Entry("app", "app/settings.json", target));
        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);
        Assert.Equal(ConfigSyncStatus.Modified, plan.Items.Single().Status);

        var result = await _service.ApplyAsync(plan);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Applied);
        Assert.Equal("new", await File.ReadAllTextAsync(target));

        var item = result.Items.Single();
        Assert.True(item.BackedUp);
        Assert.NotNull(item.BackupPath);
        Assert.Equal("old", await File.ReadAllTextAsync(item.BackupPath!));
        Assert.StartsWith(_appPaths.RootDirectory, item.BackupPath!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Apply_Merges_Json_And_Preserves_Unknown_Keys()
    {
        WriteSource("app/settings.json", "{\"editor\":{\"fontSize\":15,\"wordWrap\":true},\"telemetry\":\"off\"}");
        var target = Path.Combine(_system, "app", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        await File.WriteAllTextAsync(target, "{\"editor\":{\"fontSize\":12},\"other\":1}");

        var manifest = Manifest(Entry("app", "app/settings.json", target, ConfigApplyStrategy.JsonMerge));
        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);
        await _service.ApplyAsync(plan);

        var json = JsonNode.Parse(await File.ReadAllTextAsync(target))!.AsObject();
        Assert.Equal(15, (int)json["editor"]!["fontSize"]!);
        Assert.True((bool)json["editor"]!["wordWrap"]!);
        Assert.Equal("off", (string?)json["telemetry"]);
        Assert.Equal(1, (int)json["other"]!);
    }

    [Fact]
    public async Task Apply_TextAppend_Is_Idempotent()
    {
        WriteSource("shell/profile.ps1", "# WinHello\nalias ll=Get-ChildItem\n");
        var target = Path.Combine(_system, "shell", "profile.ps1");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        await File.WriteAllTextAsync(target, "# existing\n");

        var manifest = Manifest(Entry("profile", "shell/profile.ps1", target, ConfigApplyStrategy.TextAppend));
        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);
        await _service.ApplyAsync(plan);

        var afterFirst = await File.ReadAllTextAsync(target);
        Assert.Contains("# existing", afterFirst, StringComparison.Ordinal);
        Assert.Contains("alias ll=Get-ChildItem", afterFirst, StringComparison.Ordinal);

        var secondPlan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);
        await _service.ApplyAsync(secondPlan);

        var afterSecond = await File.ReadAllTextAsync(target);
        Assert.Equal(
            1,
            afterSecond.Split("alias ll=Get-ChildItem", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public async Task Plan_Reports_Missing_Source()
    {
        var manifest = Manifest(Entry(
            "missing",
            "missing/settings.json",
            Path.Combine(_system, "missing.json")));

        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);

        Assert.Equal(ConfigSyncStatus.MissingSource, plan.Items.Single().Status);
        Assert.False(plan.HasChanges);
    }

    [Fact]
    public async Task Plan_Filters_By_Profile()
    {
        WriteSource("a.json", "{}");
        WriteSource("b.json", "{}");
        var manifest = new ManifestDocument
        {
            Files = new[]
            {
                Entry("desktop", "a.json", Path.Combine(_system, "a.json"), tags: new[] { DeviceProfile.Desktop }),
                Entry("laptop", "b.json", Path.Combine(_system, "b.json"), tags: new[] { DeviceProfile.Laptop }),
            },
        };

        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Laptop);

        Assert.Single(plan.Items);
        Assert.Equal("laptop", plan.Items[0].Entry.Id);
    }

    [Fact]
    public async Task Apply_Closes_Processes_Named_By_Manifest()
    {
        WriteSource("app/settings.json", "new");
        var target = Path.Combine(_system, "app.json");
        var manifest = Manifest(Entry(
            "app",
            "app/settings.json",
            target,
            processes: new[] { "Code", "WindowsTerminal" }));

        var plan = await _service.PlanAsync(manifest, _configs, DeviceProfile.Desktop);
        await _service.ApplyAsync(plan);

        Assert.Equal(new[] { "Code", "WindowsTerminal" }, _processes.Closed);
        Assert.Contains(_logger.Messages, message => message.Contains("Закрываю процессы", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Backup_Copies_System_File_Into_Repository()
    {
        var repositoryFile = Path.Combine(_configs, "app", "settings.json");
        var systemFile = Path.Combine(_system, "settings.json");
        await File.WriteAllTextAsync(systemFile, "from-system");

        var manifest = Manifest(Entry("app", "app/settings.json", systemFile));
        var plan = await _backup.PlanAsync(manifest, _configs, DeviceProfile.Desktop);

        Assert.Equal(ConfigSyncStatus.New, plan.Items.Single().Status);

        var result = await _backup.BackupAsync(plan);

        Assert.True(result.Succeeded);
        Assert.Equal("from-system", await File.ReadAllTextAsync(repositoryFile));
    }

    [Fact]
    public async Task Backup_Reports_Unchanged_When_Hashes_Match()
    {
        WriteSource("app/settings.json", "same");
        var systemFile = Path.Combine(_system, "settings.json");
        await File.WriteAllTextAsync(systemFile, "same");

        var manifest = Manifest(Entry("app", "app/settings.json", systemFile));
        var plan = await _backup.PlanAsync(manifest, _configs, DeviceProfile.Desktop);

        Assert.Equal(ConfigSyncStatus.Unchanged, plan.Items.Single().Status);
        Assert.False(plan.HasChanges);
    }

    private string WriteSource(string relativePath, string content)
    {
        var path = Path.Combine(_configs, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private static ManifestDocument Manifest(params ConfigFileEntry[] entries) =>
        new() { Files = entries };

    private static ConfigFileEntry Entry(
        string id,
        string source,
        string target,
        ConfigApplyStrategy strategy = ConfigApplyStrategy.Overwrite,
        IReadOnlyList<string>? processes = null,
        IReadOnlyList<DeviceProfile>? tags = null) => new()
    {
        Id = id,
        Source = source,
        Target = target,
        Strategy = strategy,
        Processes = processes ?? Array.Empty<string>(),
        Tags = tags ?? Array.Empty<DeviceProfile>(),
    };

    public void Dispose()
    {
        _appPaths.Dispose();
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch
        {
            // Best effort cleanup.
        }
    }
}
