using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Abstractions;
using WinHello.Infrastructure.DependencyInjection;

namespace WinHello.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var builder = new ServiceCollection();
        builder.AddWinHelloCore();
        _services = builder.BuildServiceProvider();

        _services.GetRequiredService<IAppLogger>().Info("WinHello starting.");

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
