using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Tweaks;

namespace WinHello.App.ViewModels;

/// <summary>One tweak as shown in the tweaks table.</summary>
public sealed record TweakRowViewModel(
    string Id,
    string Name,
    string Category,
    string Location,
    string Desired,
    string Current,
    bool NeedsChange,
    bool? Failed);

public sealed partial class TweaksViewModel : PageViewModelBase
{
    private readonly ITweakService _service;
    private readonly AppData _data;

    public TweaksViewModel(
        ITweakService service,
        AppData data,
        SessionState session,
        IAppLogger logger)
        : base(session, logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _data = data ?? throw new ArgumentNullException(nameof(data));

        Session.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(SessionState.Profile))
            {
                _ = RefreshAsync();
            }
        };

        _ = RefreshAsync();
    }

    public ObservableCollection<TweakRowViewModel> Rows { get; } = new();

    [ObservableProperty]
    private string _summary = "Загрузка твиков...";

    [RelayCommand]
    private Task RefreshAsync() => RunAsync("Чтение реестра...", () =>
    {
        var document = _data.LoadTweaks();
        var plan = _service.Plan(document, Session.Profile);

        Rows.Clear();
        foreach (var item in plan)
        {
            var name = string.IsNullOrEmpty(item.Tweak.Value) ? "(по умолчанию)" : item.Tweak.Value;
            Rows.Add(new TweakRowViewModel(
                item.Tweak.Id,
                item.Tweak.Name,
                TranslateCategory(item.Tweak.Category),
                $"{item.Tweak.Registry} :: {name}",
                Format(item.Desired),
                Format(item.Current),
                item.NeedsChange,
                item.Error is null ? null : true));
        }

        var errors = plan.Count(item => item.Error is not null);
        Summary =
            $"Профиль {ProfileTitle(Session.Profile)}: {plan.Count} твиков, " +
            $"к применению {plan.Count(item => item.NeedsChange)}, ошибок {errors}.";
        return Task.CompletedTask;
    });

    [RelayCommand]
    private Task ApplyAsync() => RunAsync("Применение твиков...", async () =>
    {
        var document = _data.LoadTweaks();
        var result = await _service.ApplyAsync(document, Session.Profile).ConfigureAwait(true);

        Summary =
            $"Применено: {result.Applied}, уже было: {result.AlreadyApplied}, ошибок: {result.Failed}.";

        await RefreshAsync().ConfigureAwait(true);
        if (!result.Succeeded)
        {
            Error = string.Join(Environment.NewLine, result.Errors.Select(e => $"{e.TweakId}: {e.Message}"));
        }
    });

    [RelayCommand]
    private Task RevertAsync() => RunAsync("Откат твиков...", async () =>
    {
        var result = await _service.RevertAsync().ConfigureAwait(true);
        Summary = result.Reverted == 0
            ? "Журнал пуст: откатывать нечего."
            : $"Откачено: {result.Reverted}, ошибок: {result.Failed}.";

        await RefreshAsync().ConfigureAwait(true);
        if (!result.Succeeded)
        {
            Error = string.Join(Environment.NewLine, result.Errors.Select(e => $"{e.TweakId}: {e.Message}"));
        }
    });

    private static string Format(RegistryValueData? data) =>
        data is null ? "(нет)" : TweakValueConverter.Format(data);

    internal static string ProfileTitle(Core.Models.DeviceProfile profile) => profile switch
    {
        Core.Models.DeviceProfile.Desktop => "Desktop",
        Core.Models.DeviceProfile.Laptop => "Laptop",
        _ => "Common",
    };

    private static string TranslateCategory(TweakCategory category) => category switch
    {
        TweakCategory.Privacy => "Приватность",
        TweakCategory.Telemetry => "Телеметрия",
        TweakCategory.Interface => "Интерфейс",
        TweakCategory.Power => "Питание",
        TweakCategory.System => "Система",
        TweakCategory.Gaming => "Игры",
        _ => category.ToString(),
    };
}
