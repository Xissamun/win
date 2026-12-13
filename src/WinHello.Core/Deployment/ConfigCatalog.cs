using WinHello.Core.Models;

namespace WinHello.Core.Deployment;

/// <summary>Request to start managing one more configuration file.</summary>
public sealed record ConfigCatalogAddRequest(
    string SourcePath,
    string? TargetPath,
    string? Id,
    ConfigApplyStrategy Strategy,
    IReadOnlyList<DeviceProfile> Tags,
    IReadOnlyList<string> Processes);

/// <summary>Result of adding an entry to the configuration manifest.</summary>
public sealed record ConfigCatalogAddResult(
    bool Succeeded,
    string? Id,
    string? Source,
    string? Target,
    string? Error);

/// <summary>Copies a file into <c>configs/</c> and registers it in the manifest.</summary>
public interface IConfigCatalogService
{
    ConfigCatalogAddResult Add(
        ConfigCatalogAddRequest request,
        string configsRoot,
        string manifestPath);
}
