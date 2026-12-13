using System.Text.Json;
using WinHello.Infrastructure.Deployment;
using WinHello.Infrastructure.Locations;
using WinHello.Infrastructure.Security;
using WinHello.Infrastructure.Tweaks;

namespace WinHello.Tests.Locations;

public sealed class EmbeddedDataStoreTests
{
    private static readonly string[] RequiredFiles =
    [
        "tweaks.json",
        "asr-rules.json",
        "defender.json",
        "exploit-protection.json",
        "manifest.json",
        "winget.json",
        "github.json",
        "manual.json",
        "schema/asr-rules.schema.json",
        "schema/defender.schema.json",
        "schema/exploit-protection.schema.json",
        "schema/github.schema.json",
        "schema/manifest.schema.json",
        "schema/manual.schema.json",
        "schema/tweaks.schema.json",
        "schema/winget.schema.json",
    ];

    [Fact]
    public void Embeds_Every_Runtime_Document()
    {
        foreach (var file in RequiredFiles)
        {
            Assert.True(EmbeddedDataStore.Contains(file), $"Не встроен файл data/{file}");
        }
    }

    [Fact]
    public void Extracts_Parseable_Documents()
    {
        var root = CreateRoot();

        try
        {
            var data = EmbeddedDataStore.Extract(root);
            Assert.Equal(Path.Combine(root, "data"), data);

            var loader = new DeploymentDataLoader();
            Assert.NotEmpty(loader.LoadManifest(Path.Combine(data, "manifest.json")).Files);
            Assert.NotEmpty(loader.LoadWinget(Path.Combine(data, "winget.json")).Packages);
            Assert.NotEmpty(loader.LoadGithub(Path.Combine(data, "github.json")).Packages);
            Assert.NotEmpty(loader.LoadManual(Path.Combine(data, "manual.json")).Items);

            Assert.NotEmpty(new TweaksLoader().Load(Path.Combine(data, "tweaks.json")).Tweaks);

            var security = new SecuritySettingsLoader().Load(
                Path.Combine(data, "asr-rules.json"),
                Path.Combine(data, "defender.json"),
                Path.Combine(data, "exploit-protection.json"));
            Assert.NotEmpty(security.Asr.Rules);
            Assert.NotEmpty(security.Defender.Settings);
            Assert.NotEmpty(security.ExploitProtection.Mitigations);

            foreach (var schema in Directory.EnumerateFiles(
                         Path.Combine(data, "schema"), "*.json"))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(schema));
                Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
            }
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public void Does_Not_Rewrite_Unchanged_Files()
    {
        var root = CreateRoot();

        try
        {
            var data = EmbeddedDataStore.Extract(root);
            var manifest = Path.Combine(data, "manifest.json");
            var stamp = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(manifest, stamp);

            EmbeddedDataStore.Extract(root);

            Assert.Equal(stamp, File.GetLastWriteTimeUtc(manifest));
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public void Rejects_Unknown_Or_Foreign_Paths()
    {
        Assert.False(EmbeddedDataStore.Contains("missing.json"));
        Assert.False(EmbeddedDataStore.Contains("../escape.json"));
        Assert.False(EmbeddedDataStore.TryResolveEmbeddedFile("configs/manifest.json", out _));
    }

    private static string CreateRoot() =>
        Path.Combine(Path.GetTempPath(), "winhello-embedded-" + Guid.NewGuid().ToString("N"));

    private static void Delete(string root)
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
