using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Models;

namespace WinHello.App.ViewModels;

public sealed record ProfileOption(DeviceProfile Value, string Title);

public sealed record NavigationItem(string Title, string Glyph, PageViewModelBase Page);

public sealed record LogLineViewModel(string Time, string Level, string Message);

/// <summary>Shell view model: navigation, profile, status line and log console.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private const int MaxLogLines = 600;

    private readonly SessionState _session;
    private readonly IAppLogger _logger;

    public MainViewModel(
        IServiceProvider services,
        SessionState session,
        LogConsoleSink sink,
        IAppLogger logger)
    {
        ArgumentNullException.ThrowIfNull(services);
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        ProfileOptions = new[]
        {
            new ProfileOption(DeviceProfile.Desktop, "Desktop — настольный ПК"),
            new ProfileOption(DeviceProfile.Laptop, "Laptop — ноутбук"),
        };

        _selectedProfile = ProfileOptions.First(option => option.Value == session.Profile);

        Pages = new[]
        {
            new NavigationItem("Обзор", "\uE80F", services.GetRequiredService<DashboardViewModel>()),
            new NavigationItem("Твики", "\uE713", services.GetRequiredService<TweaksViewModel>()),
            new NavigationItem("Безопасность", "\uE72E", services.GetRequiredService<SecurityViewModel>()),
            new NavigationItem("Программы", "\uE7B8", services.GetRequiredService<SoftwareViewModel>()),
            new NavigationItem("Конфиги", "\uE8A5", services.GetRequiredService<ConfigsViewModel>()),
            new NavigationItem("Обслуживание", "\uE90F", services.GetRequiredService<MaintenanceViewModel>()),
        };

        _selectedNavigation = Pages[0];
        _currentPage = Pages[0].Page;

        sink.Written += OnLogWritten;

        Version = ShortVersion(Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

        _logger.Info("WinHello готов к работе.");
    }

    public IReadOnlyList<NavigationItem> Pages { get; }

    public IReadOnlyList<ProfileOption> ProfileOptions { get; }

    public ObservableCollection<LogLineViewModel> Logs { get; } = new();

    public string Version { get; }

    public string MachineName => Environment.MachineName;

    [ObservableProperty]
    private NavigationItem _selectedNavigation;

    [ObservableProperty]
    private PageViewModelBase _currentPage;

    [ObservableProperty]
    private ProfileOption _selectedProfile;

    [ObservableProperty]
    private double _logPanelHeight = 170;

    [ObservableProperty]
    private bool _isLogVisible = true;

    partial void OnSelectedNavigationChanged(NavigationItem value)
    {
        if (value is not null)
        {
            CurrentPage = value.Page;
        }
    }

    partial void OnSelectedProfileChanged(ProfileOption value)
    {
        if (value is not null && _session.Profile != value.Value)
        {
            _session.Profile = value.Value;
            _logger.Info($"Профиль устройства: {value.Title}.");
        }
    }

    [RelayCommand]
    private void ToggleLog()
    {
        IsLogVisible = !IsLogVisible;
        LogPanelHeight = IsLogVisible ? 170 : 0;
    }

    [RelayCommand]
    private void ClearLogs() => Logs.Clear();

    private static string ShortVersion(string? informationalVersion) =>
        string.IsNullOrWhiteSpace(informationalVersion)
            ? "0.1.0"
            : informationalVersion.Split('+')[0];

    private void OnLogWritten(LogEntry entry)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        dispatcher.BeginInvoke(() =>
        {
            Logs.Add(new LogLineViewModel(
                entry.Timestamp.ToString("HH:mm:ss"),
                entry.Level.ToString(),
                entry.Message));

            while (Logs.Count > MaxLogLines)
            {
                Logs.RemoveAt(0);
            }
        });
    }
}
