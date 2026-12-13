using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinHello.App.Services;
using WinHello.Core.Abstractions;
using WinHello.Core.Security;

namespace WinHello.App.ViewModels;

public sealed record SecurityRowViewModel(
    string Area,
    string Subject,
    string Current,
    string Desired,
    bool NeedsChange,
    string? Error);

public sealed partial class SecurityViewModel : PageViewModelBase
{
    private readonly ISecurityService _security;
    private readonly AppData _data;
    private readonly IUserDialog _dialogs;

    public SecurityViewModel(
        ISecurityService security,
        AppData data,
        IUserDialog dialogs,
        SessionState session,
        IAppLogger logger)
        : base(session, logger)
    {
        _security = security ?? throw new ArgumentNullException(nameof(security));
        _data = data ?? throw new ArgumentNullException(nameof(data));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

        _ = RefreshAsync();
    }

    public ObservableCollection<SecurityRowViewModel> Rows { get; } = new();

    [ObservableProperty]
    private string _defenderText = "не проверено";

    [ObservableProperty]
    private string _tamperText = "не проверено";

    [ObservableProperty]
    private string _restorePointText = "не проверено";

    [ObservableProperty]
    private string _summary = "Нажмите «План», чтобы прочитать текущие политики.";

    [ObservableProperty]
    private bool _canApply;

    [ObservableProperty]
    private int _changes;

    [RelayCommand]
    private Task RefreshAsync() => RunAsync("Чтение политик безопасности...", async () =>
    {
        var settings = _data.LoadSecurity();
        var plan = await _security.PlanAsync(settings).ConfigureAwait(true);
        Fill(plan.Items, plan.DefenderAvailable, plan.TamperProtectionEnabled, plan.RestorePoint);

        Changes = plan.Items.Count(item => item.NeedsChange && item.Error is null);
        CanApply = plan.CanApply;
        Summary = plan.CanApply
            ? $"Изменений: {Changes}. Можно применять."
            : "Применение заблокировано: проверьте System Restore, права и конфигурацию.";
    });

    [RelayCommand]
    private Task ApplyAsync()
    {
        if (!_dialogs.Confirm(
                "Применение политик безопасности",
                "Будет создана точка восстановления, затем изменены ASR, Defender и Exploit Protection. " +
                "Продолжить?"))
        {
            return Task.CompletedTask;
        }

        return RunAsync("Применение политик безопасности...", async () =>
        {
            var settings = _data.LoadSecurity();
            var result = await _security.ApplyAsync(settings).ConfigureAwait(true);

            Summary = result.Succeeded
                ? $"Готово: ASR {result.AsrApplied}, Defender {result.DefenderApplied}, " +
                  $"митигации {result.MitigationsApplied}. Точка: " +
                  (result.RestorePointCreated ? "создана." : "нет.")
                : $"Ошибки: {result.Issues.Count}. Снимок сохранён для отката.";

            if (result.Warnings.Count > 0)
            {
                Error = string.Join(Environment.NewLine, result.Warnings);
            }
            else if (!result.Succeeded)
            {
                Error = string.Join(
                    Environment.NewLine,
                    result.Issues.Select(issue => $"{issue.Area}/{issue.Subject}: {issue.Message}"));
            }

            await RefreshAsync().ConfigureAwait(true);
        });
    }

    [RelayCommand]
    private Task VerifyAsync() => RunAsync("Проверка политик...", async () =>
    {
        var settings = _data.LoadSecurity();
        var verification = await _security.VerifyAsync(settings).ConfigureAwait(true);

        Rows.Clear();
        foreach (var item in verification.Items)
        {
            Rows.Add(new SecurityRowViewModel(
                TranslateArea(item.Area),
                item.Subject,
                item.Actual,
                item.Expected,
                !item.Ok,
                item.Ok ? null : "значение не совпадает"));
        }

        Summary = verification.Succeeded
            ? "Все управляемые политики совпадают с конфигурацией."
            : $"Расхождений: {verification.Items.Count(item => !item.Ok)}.";

        Changes = verification.Items.Count(item => !item.Ok);

        DefenderText = "проверено";
        TamperText = verification.TamperProtectionEnabled ? "включён" : "выключен";
        RestorePointText = verification.RestorePoint.Available
            ? $"доступен ({verification.RestorePoint.Count})"
            : verification.RestorePoint.Error ?? "недоступен";
    });

    [RelayCommand]
    private Task RevertAsync()
    {
        if (!_dialogs.Confirm(
                "Откат политик безопасности",
                "Вернуть ASR, Defender и Exploit Protection к значениям из снимка?"))
        {
            return Task.CompletedTask;
        }

        return RunAsync("Откат политик...", async () =>
        {
            var result = await _security.RevertAsync().ConfigureAwait(true);
            Summary = !result.SnapshotFound
                ? "Снимок не найден: откатывать нечего."
                : result.Succeeded
                    ? $"Восстановлено: ASR {result.AsrRestored}, Defender {result.DefenderRestored}, " +
                      $"митигации {result.MitigationsRestored}."
                    : $"Ошибки: {result.Issues.Count}.";

            if (!result.Succeeded)
            {
                Error = string.Join(
                    Environment.NewLine,
                    result.Issues.Select(issue => $"{issue.Area}/{issue.Subject}: {issue.Message}"));
            }

            await RefreshAsync().ConfigureAwait(true);
        });
    }

    private void Fill(
        IReadOnlyList<SecurityPlanItem> items,
        bool defenderAvailable,
        bool tamperProtection,
        RestorePointStatus restorePoint)
    {
        Rows.Clear();
        foreach (var item in items)
        {
            Rows.Add(new SecurityRowViewModel(
                TranslateArea(item.Area),
                item.Subject,
                item.Current,
                item.Desired,
                item.NeedsChange,
                item.Error));
        }

        DefenderText = defenderAvailable ? "доступен" : "недоступен";
        TamperText = tamperProtection
            ? "включён — Defender может отклонить изменения"
            : "выключен";
        RestorePointText = restorePoint.Available
            ? $"доступен, точек {restorePoint.Count}"
            : restorePoint.Error ?? "недоступен";
    }

    private static string TranslateArea(SecurityArea area) => area switch
    {
        SecurityArea.AttackSurfaceReduction => "ASR",
        SecurityArea.DefenderPreferences => "Defender",
        SecurityArea.ExploitProtection => "Exploit Protection",
        SecurityArea.RestorePoint => "Точка восстановления",
        SecurityArea.TamperProtection => "Tamper Protection",
        _ => area.ToString(),
    };
}
