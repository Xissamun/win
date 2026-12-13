using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Deployment;
using WinHello.Core.Git;
using WinHello.Core.Software;

namespace WinHello.App.ViewModels;

public sealed record ConfigRowViewModel(
    string Id,
    string Source,
    string Target,
    string Status,
    bool HasChanges,
    string? Error);

public sealed partial class ConfigsViewModel : PageViewModelBase
{
    private readonly IConfigDeploymentService _deployment;
    private readonly IConfigBackupService _backup;
    private readonly IConfigCatalogService _catalog;
    private readonly IGitService _git;
    private readonly IUserDialog _dialogs;
    private readonly ILinkLauncher _launcher;
    private readonly AppData _data;

    public ConfigsViewModel(
        IConfigDeploymentService deployment,
        IConfigBackupService backup,
        IConfigCatalogService catalog,
        IGitService git,
        IUserDialog dialogs,
        ILinkLauncher launcher,
        AppData data,
        SessionState session,
        IAppLogger logger)
        : base(session, logger)
    {
        _deployment = deployment ?? throw new ArgumentNullException(nameof(deployment));
        _backup = backup ?? throw new ArgumentNullException(nameof(backup));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _git = git ?? throw new ArgumentNullException(nameof(git));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        _data = data ?? throw new ArgumentNullException(nameof(data));

        Session.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(SessionState.Profile))
            {
                _ = PlanAsync();
            }
        };

        _ = PlanAsync();
    }

    public ObservableCollection<ConfigRowViewModel> Rows { get; } = new();

    public string ConfigsRoot => _data.ConfigsRoot;

    public string RepositoryRoot => _data.RepositoryRoot;

    [ObservableProperty]
    private string _summary = "Нажмите «План», чтобы сравнить хеши файлов.";

    [ObservableProperty]
    private string _gitText = "Состояние git не проверялось.";

    [RelayCommand]
    private Task PlanAsync() => RunAsync("Сравнение конфигов...", PlanCoreAsync);

    private async Task PlanCoreAsync()
    {
        var manifest = _data.LoadManifest();
        var plan = await _deployment
            .PlanAsync(manifest, _data.ConfigsRoot, Session.Profile)
            .ConfigureAwait(true);

        Fill(plan);
        Summary =
            $"{plan.Items.Count} файлов, к изменению {plan.Changes}, ошибок {plan.Errors}.";

        var status = await _git.GetStatusAsync(_data.RepositoryRoot).ConfigureAwait(true);
        GitText = status.IsRepository
            ? $"Ветка {status.Branch ?? "(detached)"}, изменённых файлов {status.ChangedFiles.Count}."
            : status.Error ?? "Репозиторий не найден.";
    }

    [RelayCommand]
    private Task AddAsync()
    {
        var request = _dialogs.PromptForConfig(_data.ConfigsRoot);
        if (request is null)
        {
            return Task.CompletedTask;
        }

        return RunAsync("Добавление конфига в манифест...", async () =>
        {
            var result = _catalog.Add(request, _data.ConfigsRoot, _data.ManifestPath);
            if (!result.Succeeded)
            {
                Error = result.Error;
                Summary = "Конфиг не добавлен.";
                return;
            }

            Error = string.Empty;
            Logger.Info($"Конфиг {result.Id} добавлен: {result.Source} -> {result.Target}");

            await PlanCoreAsync().ConfigureAwait(true);
            Summary = $"Добавлен «{result.Id}»: {result.Target}. " +
                      "Файл скопирован в configs, осталось выполнить git commit/push.";
        });
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        var manifest = _data.LoadManifest();
        var plan = await _deployment
            .PlanAsync(manifest, _data.ConfigsRoot, Session.Profile)
            .ConfigureAwait(true);

        if (plan.Changes == 0)
        {
            Summary = "Изменений нет: система уже соответствует репозиторию.";
            Fill(plan);
            return;
        }

        if (!_dialogs.Confirm(
                "Применение конфигов",
                $"Будет изменено файлов: {plan.Changes}. Текущие версии сохраняются в резервную копию. Продолжить?"))
        {
            return;
        }

        await RunAsync("Применение конфигов...", async () =>
        {
            var result = await _deployment.ApplyAsync(plan).ConfigureAwait(true);
            Summary =
                $"Создано {result.Created}, заменено {result.Applied}, " +
                $"пропущено {result.Skipped}, ошибок {result.Failed}.";

            if (!result.Succeeded)
            {
                Error = string.Join(
                    Environment.NewLine,
                    result.Items.Where(item => item.Error is not null)
                        .Select(item => $"{item.Entry.Id}: {item.Error}"));
            }

            var refreshed = await _deployment
                .PlanAsync(manifest, _data.ConfigsRoot, Session.Profile)
                .ConfigureAwait(true);
            Fill(refreshed);
        });
    }

    [RelayCommand]
    private async Task BackupAsync()
    {
        var manifest = _data.LoadManifest();
        var plan = await _backup
            .PlanAsync(manifest, _data.ConfigsRoot, Session.Profile)
            .ConfigureAwait(true);

        if (plan.Changes == 0)
        {
            Summary = "Изменений нет: репозиторий уже содержит актуальные файлы.";
            Fill(plan);
            return;
        }

        await RunAsync("Сохранение конфигов в репозиторий...", async () =>
        {
            var result = await _backup.BackupAsync(plan).ConfigureAwait(true);
            Summary =
                $"Создано {result.Created}, обновлено {result.Applied}, ошибок {result.Failed}.";
            Fill(plan);
        });
    }

    [RelayCommand]
    private async Task SyncAsync()
    {
        var manifest = _data.LoadManifest();
        var plan = await _backup
            .PlanAsync(manifest, _data.ConfigsRoot, Session.Profile)
            .ConfigureAwait(true);

        if (plan.Changes == 0)
        {
            Summary = "Изменений нет: синхронизация не требуется.";
            Fill(plan);
            return;
        }

        if (!_dialogs.Confirm(
                "Синхронизация с GitHub",
                $"Будет сохранено файлов: {plan.Changes}, затем выполнен git commit и git push. Продолжить?"))
        {
            return;
        }

        await RunAsync("Синхронизация конфигов...", async () =>
        {
            var result = await _backup.BackupAsync(plan).ConfigureAwait(true);
            if (!result.Succeeded)
            {
                Summary = $"Ошибок при копировании: {result.Failed}.";
                return;
            }

            var message = $"configs: sync {Environment.MachineName} " +
                $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm}";
            var commit = await _git.CommitAsync(_data.RepositoryRoot, message).ConfigureAwait(true);
            if (!commit.Succeeded)
            {
                Error = $"git commit: {commit.Error}";
                return;
            }

            var push = await _git.PushAsync(_data.RepositoryRoot).ConfigureAwait(true);
            Summary = push.Succeeded
                ? "Синхронизация завершена: изменения отправлены в GitHub."
                : "Коммит создан, но push не удался.";
            GitText = push.Succeeded ? push.Output : push.Error;
            Fill(plan);
        });
    }

    [RelayCommand]
    private void OpenConfigs() => _launcher.Open(_data.ConfigsRoot);

    private void Fill(ConfigPlan plan)
    {
        Rows.Clear();
        foreach (var item in plan.Items)
        {
            Rows.Add(new ConfigRowViewModel(
                item.Entry.Id,
                item.SourcePath,
                item.TargetPath,
                Translate(item.Status),
                item.Status is ConfigSyncStatus.New or ConfigSyncStatus.Modified,
                item.Error));
        }
    }

    private static string Translate(ConfigSyncStatus status) => status switch
    {
        ConfigSyncStatus.New => "новый",
        ConfigSyncStatus.Modified => "изменён",
        ConfigSyncStatus.Unchanged => "без изменений",
        ConfigSyncStatus.MissingSource => "нет источника",
        ConfigSyncStatus.MissingTarget => "нет файла в системе",
        _ => "ошибка",
    };
}
