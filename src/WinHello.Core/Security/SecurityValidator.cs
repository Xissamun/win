namespace WinHello.Core.Security;

/// <summary>Structural validation of the security configuration documents.</summary>
public static class SecurityValidator
{
    public static IReadOnlyList<string> Validate(SecuritySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = new List<string>();

        ValidateAsr(settings.Asr, errors);
        ValidateDefender(settings.Defender, errors);
        ValidateExploitProtection(settings.ExploitProtection, errors);

        return errors;
    }

    private static void ValidateAsr(AsrRulesDocument asr, List<string> errors)
    {
        if (asr.SchemaVersion != AsrRulesDocument.CurrentSchemaVersion)
        {
            errors.Add($"ASR: unsupported schemaVersion {asr.SchemaVersion}.");
        }

        var managed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in asr.ManagedRuleIds)
        {
            if (!Guid.TryParse(id, out _))
            {
                errors.Add($"ASR: managed rule id '{id}' is not a GUID.");
                continue;
            }

            if (!managed.Add(id))
            {
                errors.Add($"ASR: managed rule id '{id}' is duplicated.");
            }
        }

        var rules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in asr.Rules)
        {
            if (!Guid.TryParse(rule.Id, out _))
            {
                errors.Add($"ASR: rule id '{rule.Id}' is not a GUID.");
            }
            else if (!rules.Add(rule.Id))
            {
                errors.Add($"ASR: rule id '{rule.Id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(rule.Name))
            {
                errors.Add($"ASR: rule '{rule.Id}' has an empty name.");
            }

            if (rule.Mode is { } mode && !Enum.IsDefined(mode))
            {
                errors.Add($"ASR: rule '{rule.Id}' has an unsupported mode.");
            }

            if (!managed.Contains(rule.Id))
            {
                errors.Add($"ASR: rule '{rule.Id}' is missing from managedRuleIds.");
            }
        }

        foreach (var id in managed)
        {
            if (!rules.Contains(id))
            {
                errors.Add($"ASR: managed rule '{id}' has no definition.");
            }
        }
    }

    private static void ValidateDefender(DefenderSettingsDocument defender, List<string> errors)
    {
        if (defender.SchemaVersion != DefenderSettingsDocument.CurrentSchemaVersion)
        {
            errors.Add($"Defender: unsupported schemaVersion {defender.SchemaVersion}.");
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var setting in defender.Settings)
        {
            if (!DefenderValueMapping.IsSupportedName(setting.Name))
            {
                errors.Add($"Defender: unsupported setting '{setting.Name}'.");
            }
            else if (!names.Add(setting.Name))
            {
                errors.Add($"Defender: setting '{setting.Name}' is duplicated.");
            }

            if (!DefenderValueMapping.TryGetValue(setting.Name, setting.Value, out _))
            {
                errors.Add(
                    $"Defender: unsupported value '{setting.Value}' for '{setting.Name}'.");
            }
        }
    }

    private static void ValidateExploitProtection(
        ExploitProtectionDocument exploitProtection,
        List<string> errors)
    {
        if (exploitProtection.SchemaVersion != ExploitProtectionDocument.CurrentSchemaVersion)
        {
            errors.Add(
                $"ExploitProtection: unsupported schemaVersion {exploitProtection.SchemaVersion}.");
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mitigation in exploitProtection.Mitigations)
        {
            if (!MitigationNames.IsKnown(mitigation.Name))
            {
                errors.Add($"ExploitProtection: unknown mitigation '{mitigation.Name}'.");
            }
            else if (!names.Add(mitigation.Name))
            {
                errors.Add($"ExploitProtection: mitigation '{mitigation.Name}' is duplicated.");
            }
        }
    }
}
