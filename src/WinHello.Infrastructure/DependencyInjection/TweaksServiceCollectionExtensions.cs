using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Tweaks;
using WinHello.Infrastructure.RegistryAccess;
using WinHello.Infrastructure.Tweaks;

namespace WinHello.Infrastructure.DependencyInjection;

/// <summary>Registration of the tweak engine and its registry dependency.</summary>
public static class TweaksServiceCollectionExtensions
{
    public static IServiceCollection AddWinHelloTweaks(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IRegistryService, WindowsRegistryService>();
        services.AddSingleton<ITweakService, TweakService>();
        services.AddSingleton<TweaksLoader>();

        return services;
    }
}
