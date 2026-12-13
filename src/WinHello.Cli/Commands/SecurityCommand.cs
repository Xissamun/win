using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Security;
using WinHello.Infrastructure.Security;

namespace WinHello.Cli.Commands;

internal static class SecurityCommand
{
    public static async Task<int> RunAsync(string[] args, IServiceProvider provider)
    {
        if (args.Length < 2)
        {
            PrintUsage();
            return 2;
        }

        var subcommand = args[1].ToLowerInvariant();
        if (subcommand is "help" or "-h" or "--help")
        {
            PrintUsage();
            return 0;
        }

        var options = CommandLine.ParseOptions(args, startIndex: 2);

        return subcommand switch
        {
            "status" => await StatusAsync(provider),
            "revert" => await RevertAsync(provider),
            "plan" => await PlanAsync(provider, options),
            "apply" => await ApplyAsync(provider, options),
            "verify" => await VerifyAsync(provider, options),
            _ => Unknown(subcommand),
        };
    }

    private static async Task<int> StatusAsync(IServiceProvider provider)
    {
        var defender = provider.GetRequiredService<IDefenderProvider>();
        var restorePoints = provider.GetRequiredService<IRestorePointService>();
        var service = provider.GetRequiredService<ISecurityService>();

        var available = await defender.IsAvailableAsync();
        Console.WriteLine($"Defender          : {(available ? "доступен" : "недоступен")}");

        if (available)
        {
            Console.WriteLine($"Tamper Protection : {((await defender.IsTamperProtectionEnabledAsync()) ? "включён" : "выключен")}");
            var rules = await defender.GetAsrRulesAsync();
            Console.WriteLine($"ASR правил        : {rules.Count}");
        }

        var restore = await restorePoints.GetStatusAsync();
        Console.WriteLine(
            $"System Restore    : {(restore.Available ? $"доступно ({restore.Count} точек, последняя: {restore.LastCreationTime ?? "нет"})" : "недоступно")}");
        if (!string.IsNullOrWhiteSpace(restore.Error))
        {
            Console.WriteLine($"  причина         : {restore.Error}");
        }

        var snapshot = await service.GetSnapshotAsync();
        Console.WriteLine(
            snapshot is null
                ? "Снимок WinHello    : отсутствует"
                : $"Снимок WinHello    : {snapshot.CreatedAt:yyyy-MM-dd HH:mm}, ASR={snapshot.AsrRules.Count}");

        Console.WriteLine($"Повышенные права  : {CommandLine.IsElevated()}");
        return 0;
    }

    private static async Task<int> PlanAsync(
        IServiceProvider provider,
        IReadOnlyDictionary<string, string?> options)
    {
        var settings = LoadSettings(provider, options);
        var service = provider.GetRequiredService<ISecurityService>();
        var plan = await service.PlanAsync(settings);

        PrintPlan(plan);
        return plan.CanApply ? 0 : 1;
    }

    private static async Task<int> ApplyAsync(
        IServiceProvider provider,
        IReadOnlyDictionary<string, string?> options)
    {
        var settings = LoadSettings(provider, options);
        var service = provider.GetRequiredService<ISecurityService>();

        if (CommandLine.HasFlag(options, "dry-run"))
        {
            Console.WriteLine("Dry run: изменения не применяются.");
            PrintPlan(await service.PlanAsync(settings));
            return 0;
        }

        if (!CommandLine.IsElevated())
        {
            Console.Error.WriteLine(
                "Ошибка: применение настроек безопасности требует прав администратора.");
            return 1;
        }

        var result = await service.ApplyAsync(settings);
        Console.WriteLine(
            $"Точка восстановления: {(result.RestorePointCreated ? "создана" : "НЕ создана")}");
        Console.WriteLine(
            $"Применено: ASR={result.AsrApplied}, Defender={result.DefenderApplied}, " +
            $"Exploit Protection={result.MitigationsApplied}");

        foreach (var warning in result.Warnings)
        {
            Console.WriteLine($"  ! {warning}");
        }

        foreach (var issue in result.Issues)
        {
            Console.Error.WriteLine($"  ! [{issue.Area}] {issue.Subject}: {issue.Message}");
        }

        Console.WriteLine(result.Succeeded ? "Готово: проверка пройдена." : "Завершено с ошибками.");
        return result.Succeeded ? 0 : 1;
    }

    private static async Task<int> VerifyAsync(
        IServiceProvider provider,
        IReadOnlyDictionary<string, string?> options)
    {
        var settings = LoadSettings(provider, options);
        var service = provider.GetRequiredService<ISecurityService>();
        var verification = await service.VerifyAsync(settings);

        foreach (var item in verification.Items)
        {
            Console.WriteLine(
                $"{(item.Ok ? "OK  " : "FAIL")} [{item.Area}] {item.Subject}: " +
                $"ожидалось={item.Expected}, получено={item.Actual}");
        }

        Console.WriteLine();
        Console.WriteLine($"Tamper Protection: {(verification.TamperProtectionEnabled ? "включён" : "выключен")}");
        Console.WriteLine(
            $"System Restore   : {(verification.RestorePoint.Available ? "доступно" : "недоступно")}");
        Console.WriteLine(verification.Succeeded ? "Проверка пройдена." : "Проверка не пройдена.");
        return verification.Succeeded ? 0 : 1;
    }

    private static async Task<int> RevertAsync(IServiceProvider provider)
    {
        var service = provider.GetRequiredService<ISecurityService>();
        var snapshot = await service.GetSnapshotAsync();
        if (snapshot is null)
        {
            Console.WriteLine("Снимок безопасности не найден: откатывать нечего.");
            return 0;
        }

        if (!CommandLine.IsElevated())
        {
            Console.Error.WriteLine("Ошибка: откат настроек безопасности требует прав администратора.");
            return 1;
        }

        Console.WriteLine(
            $"Откат к снимку от {snapshot.CreatedAt:yyyy-MM-dd HH:mm}: " +
            $"ASR={snapshot.ManagedRuleIds.Count}, Defender={snapshot.DefenderPreferences.Count}, " +
            $"Mitigations={snapshot.Mitigations.Count}");

        var result = await service.RevertAsync();
        Console.WriteLine(
            $"Восстановлено: ASR={result.AsrRestored}, Defender={result.DefenderRestored}, " +
            $"Exploit Protection={result.MitigationsRestored}");

        foreach (var warning in result.Warnings)
        {
            Console.WriteLine($"  ! {warning}");
        }

        foreach (var issue in result.Issues)
        {
            Console.Error.WriteLine($"  ! [{issue.Area}] {issue.Subject}: {issue.Message}");
        }

        Console.WriteLine(result.Succeeded ? "Откат завершён." : "Откат завершён с ошибками.");
        return result.Succeeded ? 0 : 1;
    }

    private static void PrintPlan(SecurityPlan plan)
    {
        foreach (var error in plan.ValidationErrors)
        {
            Console.Error.WriteLine($"Ошибка конфигурации: {error}");
        }

        foreach (var item in plan.Items)
        {
            if (item.Error is not null)
            {
                Console.WriteLine($"  ! {item.Subject}: {item.Error}");
                continue;
            }

            var marker = item.NeedsChange ? "CHANGE" : "OK    ";
            Console.WriteLine(
                $"{marker} [{item.Area}] {item.Subject}: {item.Current} -> {item.Desired}");
        }

        Console.WriteLine();
        Console.WriteLine($"Defender         : {(plan.DefenderAvailable ? "доступен" : "недоступен")}");
        Console.WriteLine($"Tamper Protection: {(plan.TamperProtectionEnabled ? "включён" : "выключен")}");
        Console.WriteLine(
            $"System Restore   : {(plan.RestorePoint.Available ? "доступно" : "недоступно")}");
        if (!string.IsNullOrWhiteSpace(plan.RestorePoint.Error))
        {
            Console.WriteLine($"  причина       : {plan.RestorePoint.Error}");
        }

        Console.WriteLine($"Изменений        : {(plan.HasChanges ? "есть" : "нет")}");
        Console.WriteLine(
            plan.CanApply
                ? "Можно применять."
                : "Применение заблокировано.");

        if (!plan.RestorePoint.Available)
        {
            Console.WriteLine(
                "  · System Restore недоступен: включи защиту системы и запусти из-под администратора.");
        }

        if (plan.TamperProtectionEnabled)
        {
            Console.WriteLine(
                "  · Tamper Protection включён: Defender может отклонить изменения.");
        }
    }

    private static SecuritySettings LoadSettings(
        IServiceProvider provider,
        IReadOnlyDictionary<string, string?> options)
    {
        var loader = provider.GetRequiredService<SecuritySettingsLoader>();
        var asr = DataFileLocator.Find("asr-rules.json", CommandLine.GetValue(options, "asr"));
        var defender = DataFileLocator.Find("defender.json", CommandLine.GetValue(options, "defender"));
        var exploit = DataFileLocator.Find(
            "exploit-protection.json",
            CommandLine.GetValue(options, "exploit"));

        return loader.Load(asr, defender, exploit);
    }

    private static int Unknown(string subcommand)
    {
        Console.Error.WriteLine($"Неизвестная подкоманда security '{subcommand}'.");
        PrintUsage();
        return 2;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Использование:");
        Console.WriteLine("  winhello security status");
        Console.WriteLine("  winhello security plan    [--asr path] [--defender path] [--exploit path]");
        Console.WriteLine("  winhello security apply   [--dry-run] [--asr path] [--defender path] [--exploit path]");
        Console.WriteLine("  winhello security verify  [--asr path] [--defender path] [--exploit path]");
        Console.WriteLine("  winhello security revert");
    }
}
