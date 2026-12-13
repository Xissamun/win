using WinHello.Core.Software;
using WinHello.Infrastructure.Deployment;

namespace WinHello.Tests.Software;

public sealed class SoftwareDataTests
{
    private static string DataFile(string name) =>
        Path.Combine(AppContext.BaseDirectory, "data", name);

    [Fact]
    public void Bundled_Winget_Catalogue_Is_Valid()
    {
        var document = new DeploymentDataLoader().LoadWinget(DataFile("winget.json"));

        Assert.Empty(SoftwareValidator.Validate(document));
        Assert.Equal(16, document.Packages.Count);
        Assert.Contains(document.Packages, package => package.Id == "Microsoft.PowerShell");
    }

    [Fact]
    public void Bundled_Github_Catalogue_Is_Valid()
    {
        var document = new DeploymentDataLoader().LoadGithub(DataFile("github.json"));

        Assert.Empty(SoftwareValidator.Validate(document));
        Assert.Equal(3, document.Packages.Count);
        Assert.All(document.Packages, package => Assert.Contains('/', package.Repo));
    }

    [Fact]
    public void Bundled_Manual_Catalogue_Is_Valid()
    {
        var document = new DeploymentDataLoader().LoadManual(DataFile("manual.json"));

        Assert.Empty(SoftwareValidator.Validate(document));
        Assert.Contains(document.Items, item => item.Id == "nvidia-driver");
    }

    [Fact]
    public void Bundled_Manifest_Is_Valid()
    {
        var manifest = new DeploymentDataLoader().LoadManifest(DataFile("manifest.json"));

        Assert.Empty(Core.Deployment.ConfigManifestValidator.Validate(manifest));
        Assert.Contains(manifest.Files, entry => entry.Id == "vscode-settings");
    }

    [Fact]
    public void Validator_Rejects_Bad_Github_Entry()
    {
        var document = new GithubDocument
        {
            Packages = new[]
            {
                new GithubPackage
                {
                    Id = "bad",
                    Repo = "missing-slash",
                    AssetPattern = "[",
                    Installer = GithubInstaller.Exe,
                    Sha256 = "xyz",
                },
            },
        };

        var errors = SoftwareValidator.Validate(document);

        Assert.Contains(errors, error => error.Contains("owner/name", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("regular expression", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("64 hex", StringComparison.Ordinal));
    }

    [Fact]
    public void Validator_Rejects_Duplicate_Winget_Packages()
    {
        var document = new WingetDocument
        {
            Packages = new[]
            {
                new WingetPackage { Id = "A" },
                new WingetPackage { Id = "a" },
            },
        };

        Assert.Contains(
            SoftwareValidator.Validate(document),
            error => error.Contains("duplicated", StringComparison.Ordinal));
    }
}
