using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Maintenance;

namespace WinHello.App.ViewModels;

public sealed partial class MaintenanceViewModel : PageViewModelBase
{
    private readonly IMaintenanceService _maintenance;

    public MaintenanceViewModel(
        IMaintenanceService maintenance,
        SessionState session,
        IAppLogger logger)
        : base(session, logger)
    {
        _maintenance = maintenance ?? throw new ArgumentNullException(nameof(maintenance));
        _ = StatusAsync();
    }

    [ObservableProperty]
    private string _restoreStatus = "не проверено";

    [ObservableProperty]
    private string _lastResult = "Готов к работе.";

    [RelayCommand]
    private Task StatusAsync() => RunAsync("Проверка System Restore...", async () =>
    {
        var status = await _maintenance.GetRestorePointStatusAsync().ConfigureAwait(true);
        RestoreStatus = status.Available
            ? $"доступен, точек {status.Count}, последняя {status.LastCreationTime}"
            : status.Error ?? "недоступен";
    });

    [RelayCommand]
    private Task CreateRestorePointAsync() => RunAsync("Создание точки восстановления...", async () =>
    {
        var result = await _maintenance
            .CreateRestorePointAsync($"WinHello manual {DateTimeOffset.Now:yyyy-MM-dd HH:mm}")
            .ConfigureAwait(true);

        LastResult = result.Created
            ? $"Точка создана: {result.Description}"
            : result.Error ?? "Точку создать не удалось.";
        await StatusAsync().ConfigureAwait(true);
    });

    [RelayCommand]
    private Task SfcAsync() => RunAsync("Запуск SFC /scannow...", async () =>
    {
        var result = await _maintenance
            .RunSfcAsync(line => Logger.Info(line))
            .ConfigureAwait(true);

        LastResult = result.Succeeded
            ? $"SFC завершён за {result.Duration:mm\\:ss}."
            : $"SFC: код {result.ExitCode}. {result.Error}";
    });

    [RelayCommand]
    private Task DismAsync() => RunAsync("Запуск DISM /RestoreHealth...", async () =>
    {
        var result = await _maintenance
            .RunDismAsync(line => Logger.Info(line))
            .ConfigureAwait(true);

        LastResult = result.Succeeded
            ? $"DISM завершён за {result.Duration:mm\\:ss}."
            : $"DISM: код {result.ExitCode}. {result.Error}";
    });
}
