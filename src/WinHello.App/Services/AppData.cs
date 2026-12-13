using System.IO;
using WinHello.Core.Abstractions;
using WinHello.Core.Deployment;
using WinHello.Core.Models;
using WinHello.Core.Tweaks;
using WinHello.Core.Security;
using WinHello.Core.Software;
using WinHello.Infrastructure.Deployment;
using WinHello.Infrastructure.Locations;
using WinHello.Infrastructure.Security;
using WinHello.Infrastructure.Tweaks;

namespace WinHello.App.Services;

/// <summary>Resolved data, configs and repository locations for the GUI.</summary>
public sealed class AppData
{
    private readonly IAppLogger _logger;

    public AppData(IAppLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        DataDirectory = ResolveDataDirectory();
        ConfigsRoot = ResolveConfigsRoot();
        RepositoryRoot = WorkspaceLocator.FindRepositoryRoot();
    }

    public string DataDirectory { get; }

    public string ConfigsRoot { get; }

    public string RepositoryRoot { get; }

    public string TweaksFile => Path.Combine(DataDirectory, "tweaks.json");

    public string AsrFile => Path.Combine(DataDirectory, "asr-rules.json");

    public string DefenderFile => Path.Combine(DataDirectory, "defender.json");

    public string ExploitFile => Path.Combine(DataDirectory, "exploit-protection.json");

    public string ManifestFile => Path.Combine(DataDirectory, "manifest.json");

    public string ManifestPath => ManifestFile;

    public string ConfigManifestPath => ManifestFile;

    public string WingetFile => Path.Combine(DataDirectory, "winget.json");

    public string GithubFile => Path.Combine(DataDirectory, "github.json");

    public string ManualFile => Path.Combine(DataDirectory, "manual.json");

    public TweaksDocument LoadTweaks() => new TweaksLoader().Load(TweaksFile);

    public SecuritySettings LoadSecurity() =>
        new SecuritySettingsLoader().Load(AsrFile, DefenderFile, ExploitFile);

    public ManifestDocument LoadManifest() =>
        new DeploymentDataLoader().LoadManifest(ManifestFile);

    public WingetDocument LoadWinget() => new DeploymentDataLoader().LoadWinget(WingetFile);

    public GithubDocument LoadGithub() => new DeploymentDataLoader().LoadGithub(GithubFile);

    public ManualDocument LoadManual() => new DeploymentDataLoader().LoadManual(ManualFile);

    private string ResolveDataDirectory()
    {
        try
        {
            return WorkspaceLocator.FindDirectory("data");
        }
        catch (Exception ex)
        {
            _logger.Error("Каталог data не найден; распаковываю встроенные данные.", ex);
            return EmbeddedDataStore.ExtractToLocalAppData();
        }
    }

    private string ResolveConfigsRoot()
    {
        try
        {
            return WorkspaceLocator.FindDirectory("configs");
        }
        catch (DirectoryNotFoundException)
        {
            var fallback = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WinHello",
                "configs");
            Directory.CreateDirectory(fallback);
            _logger.Warning($"Каталог configs не найден; используется {fallback}.");
            return fallback;
        }
    }
}
