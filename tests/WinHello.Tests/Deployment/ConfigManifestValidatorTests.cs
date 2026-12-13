using WinHello.Core.Deployment;

namespace WinHello.Tests.Deployment;

public sealed class ConfigManifestValidatorTests
{
    [Fact]
    public void Accepts_Valid_Manifest()
    {
        var manifest = new ManifestDocument
        {
            Files = new[] { Entry("a", "a/settings.json", @"%APPDATA%\A\settings.json") },
        };

        Assert.Empty(ConfigManifestValidator.Validate(manifest));
    }

    [Fact]
    public void Rejects_Duplicate_Ids_And_Targets()
    {
        var manifest = new ManifestDocument
        {
            Files = new[]
            {
                Entry("a", "a/one.json", @"%APPDATA%\A\settings.json"),
                Entry("a", "a/two.json", @"%APPDATA%\A\settings.json"),
            },
        };

        var errors = ConfigManifestValidator.Validate(manifest);

        Assert.Contains(errors, error => error.Contains("id 'a' is duplicated", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("used by more than one", StringComparison.Ordinal));
    }

    [Fact]
    public void Rejects_Rooted_And_Traversing_Sources()
    {
        var manifest = new ManifestDocument
        {
            Files = new[]
            {
                Entry("rooted", @"C:\Windows\win.ini", @"%APPDATA%\A\a.json"),
                Entry("escaping", @"..\..\secret.json", @"%APPDATA%\A\b.json"),
            },
        };

        var errors = ConfigManifestValidator.Validate(manifest);

        Assert.Contains(errors, error => error.Contains("inside the configs directory", StringComparison.Ordinal));
        Assert.Equal(2, errors.Count(error => error.Contains("inside the configs directory", StringComparison.Ordinal)));
    }

    [Fact]
    public void Rejects_Unknown_Schema_Version()
    {
        var manifest = new ManifestDocument { SchemaVersion = 9 };

        Assert.Contains(
            ConfigManifestValidator.Validate(manifest),
            error => error.Contains("schemaVersion", StringComparison.Ordinal));
    }

    internal static ConfigFileEntry Entry(string id, string source, string target) => new()
    {
        Id = id,
        Source = source,
        Target = target,
    };
}
