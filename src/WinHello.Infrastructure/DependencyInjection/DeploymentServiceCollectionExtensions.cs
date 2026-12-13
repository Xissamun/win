using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Deployment;
using WinHello.Core.Maintenance;
using WinHello.Core.Software;
using WinHello.Infrastructure.Deployment;
using WinHello.Infrastructure.Git;
using WinHello.Infrastructure.Maintenance;
using WinHello.Infrastructure.Software;
using WinHello.Core.Git;

namespace WinHello.Infrastructure.DependencyInjection;

/// <summary>Registration of deployment, git, software and maintenance services.</summary>
public static class DeploymentServiceCollectionExtensions
{
    public static IServiceCollection AddWinHelloDeployment(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<DeploymentDataLoader>();
        services.AddSingleton<IFileHasher, FileHasher>();
        services.AddSingleton<IPathResolver, EnvironmentPathResolver>();
        services.AddSingleton<IProcessController, WindowsProcessController>();

        services.AddSingleton<IConfigDeploymentService, ConfigDeploymentService>();
        services.AddSingleton<IConfigBackupService, ConfigBackupService>();
        services.AddSingleton<IConfigCatalogService, ConfigCatalogService>();
        services.AddSingleton<IGitService, GitService>();

        services.AddSingleton<ISoftwareService, WingetService>();
        services.AddSingleton<IGithubReleaseService, GithubReleaseService>();
        services.AddSingleton<ILinkLauncher, ShellLinkLauncher>();
        services.AddSingleton<IMaintenanceService, MaintenanceService>();

        return services;
    }
}
