using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using WinHello.App.Services;
using WinHello.App.ViewModels;
using WinHello.Core.Abstractions;
using WinHello.Infrastructure.DependencyInjection;
using WinHello.Infrastructure.Logging;

namespace WinHello.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var builder = new ServiceCollection();
        builder.AddWinHelloCore();
        builder.AddWinHelloTweaks();
        builder.AddWinHelloSecurity();
        builder.AddWinHelloDeployment();

        builder.AddSingleton<LogConsoleSink>();
        builder.AddSingleton<ILogSink>(sp => sp.GetRequiredService<LogConsoleSink>());
        builder.AddSingleton<AppData>();
        builder.AddSingleton<IUserDialog, WpfDialogService>();
        builder.AddSingleton<SessionState>();
        builder.AddSingleton<MainViewModel>();

        builder.AddTransient<DashboardViewModel>();
        builder.AddTransient<TweaksViewModel>();
        builder.AddTransient<SecurityViewModel>();
        builder.AddTransient<SoftwareViewModel>();
        builder.AddTransient<ConfigsViewModel>();
        builder.AddTransient<MaintenanceViewModel>();

        builder.AddSingleton<MainWindow>();

        _services = builder.BuildServiceProvider();

        DispatcherUnhandledException += OnUnhandledException;

        try
        {
            _services.GetRequiredService<SessionState>().LoadAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _services.GetRequiredService<IAppLogger>().Error("Не удалось загрузить настройки.", ex);
        }

        var window = _services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _services?.GetService<IAppLogger>()?.Error("Необработанная ошибка интерфейса.", e.Exception);
        MessageBox.Show(
            e.Exception.Message,
            "WinHello — ошибка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
