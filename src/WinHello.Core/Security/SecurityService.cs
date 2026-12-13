using WinHello.Core.Abstractions;

namespace WinHello.Core.Security;

/// <summary>
/// Default security engine. It snapshots the original configuration, applies
/// ASR rules, Defender preferences and system-wide mitigations, verifies the
/// result and can restore the snapshot afterwards.
/// </summary>
public sealed class SecurityService : ISecurityService
{
    internal const string SnapshotKey = "security-snapshot";

    private const string RestorePointPrefix = "WinHello security baseline";

    private readonly IDefenderProvider _defender;
    private readonly IProcessMitigationProvider _mitigations;
    private readonly IRestorePointService _restorePoints;
    private readonly IStateStore _state;
    private readonly IAppLogger? _logger;

    public SecurityService(
        IDefenderProvider defender,
        IProcessMitigationProvider mitigations,
        IRestorePointService restorePoints,
        IStateStore state,
        IAppLogger? logger = null)
    {
        _defender = defender ?? throw new ArgumentNullException(nameof(defender));
        _mitigations = mitigations ?? throw new ArgumentNullException(nameof(mitigations));
        _restorePoints = restorePoints ?? throw new ArgumentNullException(nameof(restorePoints));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _logger = logger;
    }

    public async Task<SecurityPlan> PlanAsync(
        SecuritySettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = SecurityValidator.Validate(settings).ToList();
        var items = new List<SecurityPlanItem>();
        var available = false;
        var tamper = false;
        var restore = RestorePointStatus.Unavailable("Defender недоступен.");

        IReadOnlyList<AsrRuleState> asrRules = Array.Empty<AsrRuleState>();
        var preferences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var mitigations = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        try
        {
            available = await _defender.IsAvailableAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            errors.Add($"Defender: {ex.Message}");
        }

        if (!available)
        {
            errors.Add("Defender: Microsoft Defender Antivirus недоступен.");
        }
        else
        {
            try
            {
                asrRules = await _defender.GetAsrRulesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                errors.Add($"ASR: не удалось прочитать правила: {ex.Message}");
            }

            try
            {
                var names = settings.Defender.Settings
                    .Select(setting => setting.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (names.Count > 0)
                {
                    var read = await _defender
                        .GetPreferencesAsync(names, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var pair in read)
                    {
                        preferences[pair.Key] = pair.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Defender: не удалось прочитать параметры: {ex.Message}");
            }

            try
            {
                var names = settings.ExploitProtection.Mitigations
                    .Select(mitigation => mitigation.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (names.Count > 0)
                {
                    var read = await _mitigations
                        .GetSystemMitigationsAsync(names, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var pair in read)
                    {
                        mitigations[pair.Key] = pair.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add($"ExploitProtection: не удалось прочитать митигации: {ex.Message}");
            }

            try
            {
                tamper = await _defender
                    .IsTamperProtectionEnabledAsync(cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                errors.Add($"Defender: не удалось проверить Tamper Protection: {ex.Message}");
            }

            try
            {
                restore = await _restorePoints.GetStatusAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                errors.Add($"RestorePoint: {ex.Message}");
            }
        }

        foreach (var rule in settings.Asr.Rules)
        {
            var desired = AsrModes.ToAction(rule.Mode ?? settings.Asr.DefaultMode);
            var current = FindRule(asrRules, rule.Id);

            items.Add(new SecurityPlanItem(
                SecurityArea.AttackSurfaceReduction,
                rule.Name,
                current is null ? "absent" : AsrModes.Format(current.Action),
                AsrModes.Format(desired),
                current is null || current.Action != desired));
        }

        foreach (var setting in settings.Defender.Settings)
        {
            if (!DefenderValueMapping.TryGetValue(setting.Name, setting.Value, out var desired))
            {
                items.Add(new SecurityPlanItem(
                    SecurityArea.DefenderPreferences,
                    setting.Name,
                    "-",
                    setting.Value,
                    false,
                    $"Неизвестное значение '{setting.Value}'."));
                continue;
            }

            var present = preferences.TryGetValue(setting.Name, out var current);
            items.Add(new SecurityPlanItem(
                SecurityArea.DefenderPreferences,
                setting.Name,
                present ? DefenderValueMapping.Format(setting.Name, current) : "absent",
                DefenderValueMapping.Format(setting.Name, desired),
                !present || current != desired));
        }

        foreach (var mitigation in settings.ExploitProtection.Mitigations)
        {
            var desired = mitigation.Enabled ? 1 : 0;
            var present = mitigations.TryGetValue(mitigation.Name, out var current);

            items.Add(new SecurityPlanItem(
                SecurityArea.ExploitProtection,
                mitigation.Name,
                present ? FormatMitigation(current) : "absent",
                FormatMitigation(desired),
                !present || current != desired));
        }

        if (available)
        {
            items.Add(new SecurityPlanItem(
                SecurityArea.RestorePoint,
                "System Restore",
                restore.Available ? $"доступно ({restore.Count} точек)" : "недоступно",
                "доступно",
                !restore.Available));

            items.Add(new SecurityPlanItem(
                SecurityArea.TamperProtection,
                "Tamper Protection",
                tamper ? "включён" : "выключен",
                "выключен",
                tamper));
        }

        return new SecurityPlan(items, restore, tamper, available, errors);
    }

    public async Task<SecurityApplyResult> ApplyAsync(
        SecuritySettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var validation = SecurityValidator.Validate(settings);
        if (validation.Count > 0)
        {
            return SecurityApplyResult.Failed(validation
                .Select(error => new SecurityIssue(
                    SecurityArea.DefenderPreferences, "validation", error))
                .ToArray());
        }

        var warnings = new List<string>();

        bool available;
        try
        {
            available = await _defender.IsAvailableAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return SecurityApplyResult.Failed(
                new SecurityIssue(SecurityArea.DefenderPreferences, "Defender", ex.Message));
        }

        if (!available)
        {
            return SecurityApplyResult.Failed(
                new SecurityIssue(
                    SecurityArea.DefenderPreferences,
                    "Defender",
                    "Microsoft Defender Antivirus недоступен."));
        }

        try
        {
            if (await _defender
                    .IsTamperProtectionEnabledAsync(cancellationToken)
                    .ConfigureAwait(false))
            {
                warnings.Add(
                    "Tamper Protection включён: Defender может отклонить часть изменений. " +
                    "Отключи его вручную в Безопасность Windows и повтори применение.");
            }
        }
        catch (Exception ex)
        {
            warnings.Add($"Не удалось проверить Tamper Protection: {ex.Message}");
        }

        RestorePointInfo restorePoint;
        try
        {
            restorePoint = await _restorePoints
                .CreateAsync(
                    $"{RestorePointPrefix} {DateTimeOffset.Now:yyyy-MM-dd HH:mm}",
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            restorePoint = new RestorePointInfo(false, null, ex.Message);
        }

        if (!restorePoint.Created)
        {
            return new SecurityApplyResult(
                false,
                false,
                0,
                0,
                0,
                new[]
                {
                    new SecurityIssue(
                        SecurityArea.RestorePoint,
                        "restore-point",
                        restorePoint.Error ??
                        "Не удалось создать точку восстановления. Изменения безопасности не применены."),
                },
                warnings);
        }

        var managedIds = settings.Asr.ManagedRuleIds
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var preferenceNames = settings.Defender.Settings
            .Select(setting => setting.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var mitigationNames = settings.ExploitProtection.Mitigations
            .Select(mitigation => mitigation.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        IReadOnlyList<AsrRuleState> currentRules;
        IReadOnlyDictionary<string, int> currentPreferences;
        IReadOnlyDictionary<string, int> currentMitigations;

        try
        {
            currentRules = await _defender.GetAsrRulesAsync(cancellationToken).ConfigureAwait(false);
            currentPreferences = preferenceNames.Count == 0
                ? new Dictionary<string, int>()
                : await _defender
                    .GetPreferencesAsync(preferenceNames, cancellationToken)
                    .ConfigureAwait(false);
            currentMitigations = mitigationNames.Count == 0
                ? new Dictionary<string, int>()
                : await _mitigations
                    .GetSystemMitigationsAsync(mitigationNames, cancellationToken)
                    .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return new SecurityApplyResult(
                false,
                true,
                0,
                0,
                0,
                new[]
                {
                    new SecurityIssue(
                        SecurityArea.DefenderPreferences,
                        "snapshot",
                        $"Не удалось снять снимок текущих настроек: {ex.Message}"),
                },
                warnings);
        }

        var snapshot = await _state
            .ReadAsync<SecuritySnapshot>(SnapshotKey, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null)
        {
            snapshot = new SecuritySnapshot
            {
                RestorePointDescription = restorePoint.Description,
                ManagedRuleIds = managedIds.ToList(),
                AsrRules = currentRules.ToList(),
                DefenderPreferences = currentPreferences
                    .Select(pair => new DefenderPreferenceState(pair.Key, pair.Value))
                    .ToList(),
                Mitigations = currentMitigations
                    .Select(pair => new ProcessMitigationState(pair.Key, pair.Value))
                    .ToList(),
            };
        }
        else
        {
            MergeSnapshot(
                snapshot,
                managedIds,
                currentRules,
                preferenceNames,
                currentPreferences,
                mitigationNames,
                currentMitigations);
        }

        await _state.WriteAsync(SnapshotKey, snapshot, cancellationToken).ConfigureAwait(false);

        var issues = new List<SecurityIssue>();
        var asrApplied = 0;
        var defenderApplied = 0;
        var mitigationsApplied = 0;

        try
        {
            if (managedIds.Count > 0)
            {
                await _defender
                    .RemoveAsrRulesAsync(managedIds, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            issues.Add(new SecurityIssue(
                SecurityArea.AttackSurfaceReduction,
                "remove-managed-rules",
                ex.Message));
        }

        foreach (var rule in settings.Asr.Rules)
        {
            var action = AsrModes.ToAction(rule.Mode ?? settings.Asr.DefaultMode);
            try
            {
                await _defender.AddAsrRuleAsync(rule.Id, action, cancellationToken).ConfigureAwait(false);
                asrApplied++;
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.AttackSurfaceReduction,
                    rule.Name,
                    ex.Message));
            }
        }

        foreach (var setting in settings.Defender.Settings)
        {
            if (!DefenderValueMapping.TryGetValue(setting.Name, setting.Value, out var value))
            {
                continue;
            }

            try
            {
                await _defender
                    .SetPreferenceAsync(setting.Name, value, cancellationToken)
                    .ConfigureAwait(false);
                defenderApplied++;
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.DefenderPreferences,
                    setting.Name,
                    ex.Message));
            }
        }

        if (settings.ExploitProtection.Mitigations.Count > 0)
        {
            var desired = settings.ExploitProtection.Mitigations
                .ToDictionary(
                    mitigation => mitigation.Name,
                    mitigation => mitigation.Enabled ? 1 : 0,
                    StringComparer.OrdinalIgnoreCase);

            try
            {
                await _mitigations
                    .SetSystemMitigationsAsync(desired, cancellationToken)
                    .ConfigureAwait(false);
                mitigationsApplied = desired.Count;
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.ExploitProtection,
                    "system-mitigations",
                    ex.Message));
            }
        }

        var verification = await VerifyAsync(settings, cancellationToken).ConfigureAwait(false);
        foreach (var item in verification.Items.Where(item => !item.Ok))
        {
            issues.Add(new SecurityIssue(
                item.Area,
                item.Subject,
                $"Проверка не пройдена: ожидалось '{item.Expected}', получено '{item.Actual}'."));
        }

        _logger?.Info(
            $"Security apply finished: ASR={asrApplied}, Defender={defenderApplied}, " +
            $"Mitigations={mitigationsApplied}, issues={issues.Count}.");

        return new SecurityApplyResult(
            issues.Count == 0,
            true,
            asrApplied,
            defenderApplied,
            mitigationsApplied,
            issues,
            warnings);
    }

    public async Task<SecurityVerification> VerifyAsync(
        SecuritySettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var items = new List<SecurityVerificationItem>();
        var restore = RestorePointStatus.Unavailable("Defender недоступен.");
        var tamper = false;

        var validation = SecurityValidator.Validate(settings);
        foreach (var error in validation)
        {
            items.Add(new SecurityVerificationItem(
                SecurityArea.DefenderPreferences,
                "validation",
                false,
                "valid configuration",
                error));
        }

        bool available;
        try
        {
            available = await _defender.IsAvailableAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            items.Add(new SecurityVerificationItem(
                SecurityArea.DefenderPreferences,
                "Defender",
                false,
                "available",
                ex.Message));
            return new SecurityVerification(items, tamper, restore);
        }

        if (!available)
        {
            items.Add(new SecurityVerificationItem(
                SecurityArea.DefenderPreferences,
                "Defender",
                false,
                "available",
                "Microsoft Defender Antivirus недоступен."));
            return new SecurityVerification(items, tamper, restore);
        }

        var asrRules = await _defender.GetAsrRulesAsync(cancellationToken).ConfigureAwait(false);
        foreach (var rule in settings.Asr.Rules)
        {
            var desired = AsrModes.ToAction(rule.Mode ?? settings.Asr.DefaultMode);
            var current = FindRule(asrRules, rule.Id);

            items.Add(new SecurityVerificationItem(
                SecurityArea.AttackSurfaceReduction,
                rule.Name,
                current is not null && current.Action == desired,
                AsrModes.Format(desired),
                current is null ? "absent" : AsrModes.Format(current.Action)));
        }

        var preferenceNames = settings.Defender.Settings
            .Select(setting => setting.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (preferenceNames.Count > 0)
        {
            var preferences = await _defender
                .GetPreferencesAsync(preferenceNames, cancellationToken)
                .ConfigureAwait(false);

            foreach (var setting in settings.Defender.Settings)
            {
                if (!DefenderValueMapping.TryGetValue(setting.Name, setting.Value, out var desired))
                {
                    continue;
                }

                var present = preferences.TryGetValue(setting.Name, out var current);
                items.Add(new SecurityVerificationItem(
                    SecurityArea.DefenderPreferences,
                    setting.Name,
                    present && current == desired,
                    DefenderValueMapping.Format(setting.Name, desired),
                    present ? DefenderValueMapping.Format(setting.Name, current) : "absent"));
            }
        }

        var mitigationNames = settings.ExploitProtection.Mitigations
            .Select(mitigation => mitigation.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (mitigationNames.Count > 0)
        {
            var mitigations = await _mitigations
                .GetSystemMitigationsAsync(mitigationNames, cancellationToken)
                .ConfigureAwait(false);

            foreach (var mitigation in settings.ExploitProtection.Mitigations)
            {
                var desired = mitigation.Enabled ? 1 : 0;
                var present = mitigations.TryGetValue(mitigation.Name, out var current);
                items.Add(new SecurityVerificationItem(
                    SecurityArea.ExploitProtection,
                    mitigation.Name,
                    present && current == desired,
                    FormatMitigation(desired),
                    present ? FormatMitigation(current) : "absent"));
            }
        }

        try
        {
            tamper = await _defender
                .IsTamperProtectionEnabledAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            // Verification still reports the settings that could be read.
        }

        try
        {
            restore = await _restorePoints.GetStatusAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            restore = RestorePointStatus.Unavailable(ex.Message);
        }

        return new SecurityVerification(items, tamper, restore);
    }

    public async Task<SecurityRevertResult> RevertAsync(CancellationToken cancellationToken = default)
    {
        var warnings = new List<string>();
        var issues = new List<SecurityIssue>();

        var snapshot = await _state
            .ReadAsync<SecuritySnapshot>(SnapshotKey, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null)
        {
            return new SecurityRevertResult(
                false,
                false,
                false,
                0,
                0,
                0,
                new[]
                {
                    new SecurityIssue(
                        SecurityArea.DefenderPreferences,
                        "snapshot",
                        "Снимок безопасности не найден: откатывать нечего."),
                },
                warnings);
        }

        RestorePointInfo restorePoint;
        try
        {
            restorePoint = await _restorePoints
                .CreateAsync(
                    $"{RestorePointPrefix} revert {DateTimeOffset.Now:yyyy-MM-dd HH:mm}",
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            restorePoint = new RestorePointInfo(false, null, ex.Message);
        }

        if (!restorePoint.Created)
        {
            warnings.Add(
                "Точка восстановления перед откатом не создана: " +
                (restorePoint.Error ?? "неизвестная ошибка"));
        }

        var managed = new HashSet<string>(snapshot.ManagedRuleIds, StringComparer.OrdinalIgnoreCase);
        var asrRestored = 0;

        if (managed.Count > 0)
        {
            try
            {
                await _defender
                    .RemoveAsrRulesAsync(managed.ToList(), cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.AttackSurfaceReduction,
                    "remove-managed-rules",
                    ex.Message));
            }
        }

        foreach (var rule in snapshot.AsrRules.Where(rule => managed.Contains(rule.Id)))
        {
            try
            {
                await _defender
                    .AddAsrRuleAsync(rule.Id, rule.Action, cancellationToken)
                    .ConfigureAwait(false);
                asrRestored++;
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.AttackSurfaceReduction,
                    rule.Id,
                    ex.Message));
            }
        }

        var defenderRestored = 0;
        foreach (var preference in snapshot.DefenderPreferences)
        {
            try
            {
                await _defender
                    .SetPreferenceAsync(preference.Name, preference.Value, cancellationToken)
                    .ConfigureAwait(false);
                defenderRestored++;
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.DefenderPreferences,
                    preference.Name,
                    ex.Message));
            }
        }

        var mitigationsRestored = 0;
        if (snapshot.Mitigations.Count > 0)
        {
            var desired = snapshot.Mitigations
                .ToDictionary(
                    mitigation => mitigation.Name,
                    mitigation => mitigation.Value,
                    StringComparer.OrdinalIgnoreCase);

            try
            {
                await _mitigations
                    .SetSystemMitigationsAsync(desired, cancellationToken)
                    .ConfigureAwait(false);
                mitigationsRestored = desired.Count;
            }
            catch (Exception ex)
            {
                issues.Add(new SecurityIssue(
                    SecurityArea.ExploitProtection,
                    "system-mitigations",
                    ex.Message));
            }
        }

        if (issues.Count == 0)
        {
            await _state.DeleteAsync(SnapshotKey, cancellationToken).ConfigureAwait(false);
        }

        _logger?.Info(
            $"Security revert finished: ASR={asrRestored}, Defender={defenderRestored}, " +
            $"Mitigations={mitigationsRestored}, issues={issues.Count}.");

        return new SecurityRevertResult(
            issues.Count == 0,
            true,
            restorePoint.Created,
            asrRestored,
            defenderRestored,
            mitigationsRestored,
            issues,
            warnings);
    }

    public Task<SecuritySnapshot?> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
        _state.ReadAsync<SecuritySnapshot>(SnapshotKey, cancellationToken);

    private static AsrRuleState? FindRule(IReadOnlyList<AsrRuleState> rules, string id) =>
        rules.LastOrDefault(rule => string.Equals(rule.Id, id, StringComparison.OrdinalIgnoreCase));

    private static string FormatMitigation(int value) => value switch
    {
        1 => "On",
        0 => "Off",
        _ => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    private static void MergeSnapshot(
        SecuritySnapshot snapshot,
        IReadOnlyList<string> managedIds,
        IReadOnlyList<AsrRuleState> currentRules,
        IReadOnlyList<string> preferenceNames,
        IReadOnlyDictionary<string, int> currentPreferences,
        IReadOnlyList<string> mitigationNames,
        IReadOnlyDictionary<string, int> currentMitigations)
    {
        foreach (var id in managedIds)
        {
            if (snapshot.ManagedRuleIds.Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            snapshot.ManagedRuleIds.Add(id);
            var current = FindRule(currentRules, id);
            if (current is not null && !snapshot.AsrRules.Any(
                    rule => string.Equals(rule.Id, id, StringComparison.OrdinalIgnoreCase)))
            {
                snapshot.AsrRules.Add(current);
            }
        }

        foreach (var name in preferenceNames)
        {
            if (snapshot.DefenderPreferences.Any(
                    preference => string.Equals(
                        preference.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (currentPreferences.TryGetValue(name, out var value))
            {
                snapshot.DefenderPreferences.Add(new DefenderPreferenceState(name, value));
            }
        }

        foreach (var name in mitigationNames)
        {
            if (snapshot.Mitigations.Any(
                    mitigation => string.Equals(
                        mitigation.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (currentMitigations.TryGetValue(name, out var value))
            {
                snapshot.Mitigations.Add(new ProcessMitigationState(name, value));
            }
        }
    }
}
