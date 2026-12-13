using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Security;
using WinHello.Infrastructure.Security;

namespace WinHello.Infrastructure.DependencyInjection;

/// <summary>Registration of the security engine and its Windows providers.</summary>
public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddWinHelloSecurity(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<PowerShellExecutor>();
        services.AddSingleton<IDefenderProvider, WindowsDefenderProvider>();
        services.AddSingleton<IProcessMitigationProvider, WindowsProcessMitigationProvider>();
        services.AddSingleton<IRestorePointService, WindowsRestorePointService>();
        services.AddSingleton<ISecurityService, SecurityService>();
        services.AddSingleton<SecuritySettingsLoader>();

        return services;
    }
}
