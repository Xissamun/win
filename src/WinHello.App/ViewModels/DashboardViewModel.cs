using System.Security.Principal;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Security;

namespace WinHello.App.ViewModels;

/// <summary>First page: environment, security and restore-point overview.</summary>
public sealed partial class DashboardViewModel : PageViewModelBase
{
    private readonly ISecurityService _security;
    private readonly AppData _data;

    public DashboardViewModel(
        ISecurityService security,
        AppData data,
        SessionState session,
        IAppLogger logger)
        : base(session, logger)
    {
        _security = security ?? throw new ArgumentNullException(nameof(security));
        _data = data ?? throw new ArgumentNullException(nameof(data));

        MachineName = Environment.MachineName;
        WindowsVersion = Environment.OSVersion.VersionString;
        IsElevated = IsRunningAsAdmin();

        Session.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(SessionState.Profile))
            {
                OnPropertyChanged(nameof(ProfileTitle));
            }
        };

        _ = RefreshAsync();
    }

    public string ProfileTitle => TweaksViewModel.ProfileTitle(Session.Profile);

    public string MachineName { get; }

    public string WindowsVersion { get; }

    public bool IsElevated { get; }

    [ObservableProperty]
    private bool _defenderAvailable;

    [ObservableProperty]
    private bool _tamperProtection;

    public string DefenderText => DefenderAvailable ? "доступен" : "недоступен";

    public string TamperText => TamperProtection ? "включён" : "выключен";

    partial void OnDefenderAvailableChanged(bool value) => OnPropertyChanged(nameof(DefenderText));

    partial void OnTamperProtectionChanged(bool value) => OnPropertyChanged(nameof(TamperText));

    [ObservableProperty]
    private bool _restorePointAvailable;

    [ObservableProperty]
    private string _restorePointText = "не проверено";

    [ObservableProperty]
    private int _plannedChanges;

    [ObservableProperty]
    private string _securitySummary = "Нажмите «Обновить», чтобы проверить состояние.";

    [ObservableProperty]
    private string _configSummary = "Манифест ещё не проверялся.";

    [RelayCommand]
    private Task RefreshAsync() => RunAsync("Проверка состояния...", async () =>
    {
        var settings = _data.LoadSecurity();
        var plan = await _security.PlanAsync(settings).ConfigureAwait(true);

        DefenderAvailable = plan.DefenderAvailable;
        TamperProtection = plan.TamperProtectionEnabled;
        RestorePointAvailable = plan.RestorePoint.Available;
        PlannedChanges = plan.Items.Count(item => item.NeedsChange);
        RestorePointText = plan.RestorePoint.Available
            ? $"{plan.RestorePoint.Count} точек, последняя {plan.RestorePoint.LastCreationTime}"
            : plan.RestorePoint.Error ?? "недоступен";

        SecuritySummary = plan.ValidationErrors.Count > 0
            ? $"Ошибок конфигурации: {plan.ValidationErrors.Count}"
            : plan.CanApply
                ? $"Можно применить, изменений: {PlannedChanges}"
                : "Применение заблокировано: проверьте System Restore и права.";
    });

    private static bool IsRunningAsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
