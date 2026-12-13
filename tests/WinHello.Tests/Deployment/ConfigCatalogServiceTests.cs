using WinHello.Core.Deployment;
using WinHello.Core.Models;
using WinHello.Infrastructure.Deployment;

namespace WinHello.Tests.Deployment;

public sealed class ConfigCatalogServiceTests
{
    private static readonly ConfigCatalogAddRequest Request = new(
        SourcePath: string.Empty,
        TargetPath: @"%APPDATA%\NewApp\config.json",
        Id: "newapp",
        Strategy: ConfigApplyStrategy.JsonMerge,
        Tags: new[] { DeviceProfile.Common },
        Processes: new[] { "NewApp" });

    [Fact]
    public void Copies_File_And_Appends_Manifest_Entry()
    {
        using var scope = new TempWorkspace();
        var source = scope.WriteFile("source/settings.json", "{}");
        var manifest = scope.WriteFile("data/manifest.json", """{"schemaVersion":1,"files":[]}""");

        var service = new ConfigCatalogService(new DeploymentDataLoader());
        var result = service.Add(Request with { SourcePath = source }, scope.Configs, manifest);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal("newapp", result.Id);
        Assert.Equal("newapp/settings.json", result.Source);
        Assert.Equal(@"%APPDATA%\NewApp\config.json", result.Target);
        Assert.True(File.Exists(Path.Combine(scope.Configs, "newapp", "settings.json")));

        var updated = new DeploymentDataLoader().LoadManifest(manifest);
        var entry = Assert.Single(updated.Files);
        Assert.Equal("newapp", entry.Id);
        Assert.Equal(@"%APPDATA%\NewApp\config.json", entry.Target);
        Assert.Equal(ConfigApplyStrategy.JsonMerge, entry.Strategy);
        Assert.Equal(new[] { "NewApp" }, entry.Processes);
    }

    [Fact]
    public void Keeps_File_That_Already_Lives_In_Configs()
    {
        using var scope = new TempWorkspace();
        var source = scope.WriteFile("configs/existing/settings.json", "{}");
        var manifest = scope.WriteFile("data/manifest.json", """{"schemaVersion":1,"files":[]}""");

        var service = new ConfigCatalogService(new DeploymentDataLoader());
        var result = service.Add(Request with { SourcePath = source, Id = "existing" }, scope.Configs, manifest);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal("existing/settings.json", result.Source);
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void Makes_Ids_Unique_And_Rejects_Duplicate_Targets()
    {
        using var scope = new TempWorkspace();
        var source = scope.WriteFile("source/settings.json", "{}");
        var manifest = scope.WriteFile(
            "data/manifest.json",
            """{"schemaVersion":1,"files":[{"id":"newapp","source":"newapp/settings.json","target":"%APPDATA%\\NewApp\\config.json"}]}""");

        var service = new ConfigCatalogService(new DeploymentDataLoader());

        var duplicateSource = scope.WriteFile("other/settings.json", "{}");
        var idResult = service.Add(
            Request with { SourcePath = duplicateSource, TargetPath = @"%APPDATA%\Other\config.json" },
            scope.Configs,
            manifest);
        Assert.True(idResult.Succeeded, idResult.Error);
        Assert.Equal("newapp-2", idResult.Id);

        var duplicateTarget = service.Add(
            Request with { SourcePath = source, Id = "third" },
            scope.Configs,
            manifest);
        Assert.False(duplicateTarget.Succeeded);
        Assert.Contains("used by more than one", duplicateTarget.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_Missing_Source_And_Relative_Target()
    {
        using var scope = new TempWorkspace();
        var manifest = scope.WriteFile("data/manifest.json", """{"schemaVersion":1,"files":[]}""");
        var service = new ConfigCatalogService(new DeploymentDataLoader());

        var missing = service.Add(
            Request with { SourcePath = Path.Combine(scope.Root, "missing.json") },
            scope.Configs,
            manifest);
        Assert.False(missing.Succeeded);

        var source = scope.WriteFile("source/settings.json", "{}");
        var relative = service.Add(
            Request with { SourcePath = source, TargetPath = @"relative\config.json" },
            scope.Configs,
            manifest);
        Assert.False(relative.Succeeded);
        Assert.Contains("абсолютным", relative.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Tokenizes_Known_User_Roots()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var tokenized = PortablePaths.ToTokenized(Path.Combine(local, "WinHello", "data"));

        Assert.StartsWith("%LOCALAPPDATA%", tokenized, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(Path.Combine("WinHello", "data"), tokenized, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class TempWorkspace : IDisposable
    {
        public TempWorkspace()
        {
            Root = Path.Combine(Path.GetTempPath(), "winhello-catalog-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            Configs = Path.Combine(Root, "configs");
            Directory.CreateDirectory(Configs);
        }

        public string Root { get; }

        public string Configs { get; }

        public string WriteFile(string relative, string content)
        {
            var path = Path.Combine(Root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}
