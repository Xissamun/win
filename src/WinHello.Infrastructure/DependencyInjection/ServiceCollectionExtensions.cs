using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Abstractions;
using WinHello.Infrastructure.Logging;
using WinHello.Infrastructure.Paths;
using WinHello.Infrastructure.Processes;
using WinHello.Infrastructure.State;

namespace WinHello.Infrastructure.DependencyInjection;

/// <summary>Registration of the platform-agnostic application services.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers paths, file logging, the process runner and the JSON state store.
    /// UI-specific sinks (console, in-app log console) are registered by the host.
    /// </summary>
    public static IServiceCollection AddWinHelloCore(this IServiceCollection services, string? rootDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(_ => new AppPaths(rootDirectory));
        services.AddSingleton<IAppPaths>(sp => sp.GetRequiredService<AppPaths>());

        services.AddSingleton(sp => new FileLogSink(sp.GetRequiredService<IAppPaths>().LogDirectory));
        services.AddSingleton<ILogSink>(sp => sp.GetRequiredService<FileLogSink>());

        services.AddSingleton<IAppLogger, AppLogger>();
        services.AddSingleton<IProcessRunner, ProcessRunner>();
        services.AddSingleton<IStateStore>(sp =>
            new JsonStateStore(sp.GetRequiredService<IAppPaths>().StateDirectory));

        return services;
    }
}
