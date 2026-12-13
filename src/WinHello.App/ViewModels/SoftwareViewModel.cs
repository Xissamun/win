using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Software;

namespace WinHello.App.ViewModels;

public sealed record WingetRowViewModel(
    WingetPackage Package,
    string Title,
    string Id,
    string Details,
    string CategoryTitle,
    int CategoryOrder,
    bool Installed,
    bool UpgradeAvailable);

public sealed record GithubRowViewModel(
    GithubPackage Package,
    string Title,
    string Repo,
    string Installer,
    string CategoryTitle,
    int CategoryOrder);

public sealed record ManualRowViewModel(
    ManualItem Item,
    string Title,
    string Url,
    string Notes,
    string CategoryTitle,
    int CategoryOrder);

public sealed partial class SoftwareViewModel : PageViewModelBase
{
    private readonly ISoftwareService _winget;
    private readonly IGithubReleaseService _github;
    private readonly ILinkLauncher _launcher;
    private readonly IUserDialog _dialogs;
    private readonly AppData _data;
    private readonly IAppPaths _paths;
    private readonly HashSet<string> _installedIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _upgradeIds = new(StringComparer.OrdinalIgnoreCase);

    public SoftwareViewModel(
        ISoftwareService winget,
        IGithubReleaseService github,
        ILinkLauncher launcher,
        IUserDialog dialogs,
        AppData data,
        IAppPaths paths,
        SessionState session,
        IAppLogger logger)
        : base(session, logger)
    {
        _winget = winget ?? throw new ArgumentNullException(nameof(winget));
        _github = github ?? throw new ArgumentNullException(nameof(github));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _data = data ?? throw new ArgumentNullException(nameof(data));
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));

        WingetView = CreateView(WingetRows);
        GithubView = CreateView(GithubRows);
        ManualView = CreateView(ManualRows);

        Session.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(SessionState.Profile))
            {
                _ = RefreshAsync();
            }
        };

        _ = RefreshAsync();
    }

    public ObservableCollection<WingetRowViewModel> WingetRows { get; } = new();

    public ObservableCollection<GithubRowViewModel> GithubRows { get; } = new();

    public ObservableCollection<ManualRowViewModel> ManualRows { get; } = new();

    public ICollectionView WingetView { get; }

    public ICollectionView GithubView { get; }

    public ICollectionView ManualView { get; }

    [ObservableProperty]
    private string _wingetSummary = "Загрузка каталога...";

    [ObservableProperty]
    private string _githubSummary = "Загрузка каталога...";

    [ObservableProperty]
    private string _manualSummary = "Загрузка каталога...";

    [ObservableProperty]
    private bool _wingetAvailable;

    [ObservableProperty]
    private string _lastOperation = string.Empty;

    [RelayCommand]
    private Task RefreshAsync() => RunAsync("Чтение каталогов ПО...", async () =>
    {
        var winget = _data.LoadWinget();
        var github = _data.LoadGithub();
        var manual = _data.LoadManual();

        _installedIds.Clear();
        _upgradeIds.Clear();
        WingetAvailable = await _winget.IsWingetAvailableAsync().ConfigureAwait(true);

        if (WingetAvailable)
        {
            foreach (var package in await _winget.ListInstalledAsync().ConfigureAwait(true))
            {
                _installedIds.Add(package.Id);
            }

            foreach (var package in await _winget.ListUpgradesAsync().ConfigureAwait(true))
            {
                _upgradeIds.Add(package.Id);
            }
        }

        WingetRows.Clear();
        foreach (var package in winget.ForProfile(Session.Profile))
        {
            WingetRows.Add(new WingetRowViewModel(
                package,
                package.Name ?? package.Id,
                package.Id,
                package.Optional ? "опционально" : package.Scope ?? "авто",
                CategoryTitle(package.Category),
                CategoryOrder(package.Category),
                _installedIds.Contains(package.Id),
                _upgradeIds.Contains(package.Id)));
        }

        GithubRows.Clear();
        foreach (var package in github.ForProfile(Session.Profile))
        {
            GithubRows.Add(new GithubRowViewModel(
                package,
                package.Name ?? package.Id,
                package.Repo,
                package.Installer.ToString(),
                CategoryTitle(package.Category),
                CategoryOrder(package.Category)));
        }

        ManualRows.Clear();
        foreach (var item in manual.ForProfile(Session.Profile))
        {
            ManualRows.Add(new ManualRowViewModel(
                item,
                item.Name,
                item.Url,
                item.Notes ?? string.Empty,
                CategoryTitle(item.Category),
                CategoryOrder(item.Category)));
        }

        var wingetCategories = WingetRows.Select(row => row.CategoryTitle).Distinct().Count();
        WingetSummary =
            $"Профиль {TweaksViewModel.ProfileTitle(Session.Profile)}: {WingetRows.Count} пакетов " +
            $"в {wingetCategories} категориях, установлено {WingetRows.Count(row => row.Installed)}" +
            (WingetAvailable ? $", обновлений {_upgradeIds.Count}." : ", winget недоступен.");

        GithubSummary = $"{GithubRows.Count} программ из GitHub Releases.";
        ManualSummary = $"{ManualRows.Count} карточек для ручной установки.";
    });

    [RelayCommand]
    private Task InstallWingetAsync(WingetRowViewModel? row)
    {
        if (row is null)
        {
            return Task.CompletedTask;
        }

        return RunAsync($"Установка {row.Title}...", async () =>
        {
            var result = await _winget.InstallAsync(row.Package, line => Logger.Info(line)).ConfigureAwait(true);
            LastOperation = result.Succeeded
                ? $"{row.Title}: установлено."
                : $"{row.Title}: ошибка — {result.Error}";
            await RefreshAsync().ConfigureAwait(true);
        });
    }

    [RelayCommand]
    private Task InstallAllWingetAsync()
    {
        var targets = WingetRows
            .Where(row => !row.Installed && !row.Package.Optional)
            .ToList();

        if (targets.Count == 0)
        {
            LastOperation = "Все обязательные пакеты уже установлены.";
            return Task.CompletedTask;
        }

        if (!_dialogs.Confirm(
                "Установка ПО",
                $"Будет установлено пакетов: {targets.Count}. Продолжить?"))
        {
            return Task.CompletedTask;
        }

        return RunAsync("Массовая установка через winget...", async () =>
        {
            var failed = 0;
            foreach (var row in targets)
            {
                var result = await _winget
                    .InstallAsync(row.Package, line => Logger.Info(line))
                    .ConfigureAwait(true);

                if (!result.Succeeded)
                {
                    failed++;
                    Logger.Warning($"{row.Id}: {result.Error}");
                }
            }

            LastOperation = $"Установка завершена. Ошибок: {failed}.";
            await RefreshAsync().ConfigureAwait(true);
        });
    }

    [RelayCommand]
    private Task UpgradeAllAsync()
    {
        if (!_dialogs.Confirm(
                "Обновление ПО",
                "Запустить winget upgrade --all для всех пакетов?"))
        {
            return Task.CompletedTask;
        }

        return RunAsync("Обновление пакетов winget...", async () =>
        {
            var result = await _winget.UpgradeAllAsync(line => Logger.Info(line)).ConfigureAwait(true);
            LastOperation = result.Succeeded ? "Обновление завершено." : result.Error;
            await RefreshAsync().ConfigureAwait(true);
        });
    }

    [RelayCommand]
    private Task DownloadGithubAsync(GithubRowViewModel? row)
    {
        if (row is null)
        {
            return Task.CompletedTask;
        }

        return RunAsync($"Загрузка {row.Title}...", async () =>
        {
            var destination = Path.Combine(_paths.CacheDirectory, "downloads");
            var result = await _github.DownloadAsync(row.Package, destination).ConfigureAwait(true);
            LastOperation = result.Succeeded
                ? $"{row.Title}: скачано в {result.FilePath}"
                : $"{row.Title}: {result.Error}";

            if (result.Succeeded && result.FilePath is not null &&
                row.Package.Installer is not GithubInstaller.PortableZip)
            {
                LastOperation += " Запустите установщик вручную.";
            }
        });
    }

    [RelayCommand]
    private void OpenManual(ManualRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        _launcher.Open(row.Url);
        LastOperation = $"Открыто: {row.Url}";
    }

    [RelayCommand]
    private Task ExportAsync() => RunAsync("Экспорт установленных пакетов...", async () =>
    {
        var path = Path.Combine(_paths.CacheDirectory, "winget-export.json");
        var result = await _winget.ExportAsync(path).ConfigureAwait(true);
        LastOperation = result.Succeeded
            ? $"Экспорт: {path}"
            : $"Ошибка экспорта: {result.Error}";
    });

    private static ICollectionView CreateView(System.Collections.IList rows)
    {
        var view = new ListCollectionView(rows);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(WingetRowViewModel.CategoryTitle)));
        view.SortDescriptions.Add(new SortDescription(nameof(WingetRowViewModel.CategoryOrder), ListSortDirection.Ascending));
        view.SortDescriptions.Add(new SortDescription(nameof(WingetRowViewModel.Title), ListSortDirection.Ascending));
        return view;
    }

    internal static string CategoryTitle(string? category) => category?.ToLowerInvariant() switch
    {
        SoftwareCategories.Development => "Разработка",
        SoftwareCategories.Browsers => "Браузеры",
        SoftwareCategories.Communication => "Общение",
        SoftwareCategories.Media => "Аудио и видео",
        SoftwareCategories.Graphics => "Графика и 3D",
        SoftwareCategories.Gaming => "Игры и оверлеи",
        SoftwareCategories.Utilities => "Утилиты",
        SoftwareCategories.System => "Система и диагностика",
        SoftwareCategories.Security => "Безопасность",
        SoftwareCategories.Drivers => "Драйверы",
        SoftwareCategories.Runtimes => "Среды выполнения",
        SoftwareCategories.Office => "Офис",
        SoftwareCategories.Network => "Сеть и прокси",
        _ => "Прочее",
    };

    private static int CategoryOrder(string? category) => category?.ToLowerInvariant() switch
    {
        SoftwareCategories.Development => 0,
        SoftwareCategories.Browsers => 1,
        SoftwareCategories.Communication => 2,
        SoftwareCategories.Media => 3,
        SoftwareCategories.Graphics => 4,
        SoftwareCategories.Gaming => 5,
        SoftwareCategories.Utilities => 6,
        SoftwareCategories.System => 7,
        SoftwareCategories.Security => 8,
        SoftwareCategories.Drivers => 9,
        SoftwareCategories.Network => 10,
        SoftwareCategories.Runtimes => 11,
        SoftwareCategories.Office => 12,
        _ => 99,
    };
}
