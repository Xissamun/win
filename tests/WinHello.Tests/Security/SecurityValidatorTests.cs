using WinHello.Core.Security;

namespace WinHello.Tests.Security;

public sealed class SecurityValidatorTests
{
    private const string RuleId = "9e6c4e1f-7d60-472d-ba1a-a39ef669e4b2";

    [Fact]
    public void Accepts_Valid_Configuration()
    {
        Assert.Empty(SecurityValidator.Validate(Settings()));
    }

    [Fact]
    public void Rejects_Rule_Missing_From_Managed_Ids()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument
            {
                ManagedRuleIds = Array.Empty<string>(),
                Rules = new[] { Rule() },
            },
            new DefenderSettingsDocument(),
            new ExploitProtectionDocument());

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("missing from managedRuleIds", StringComparison.Ordinal));
    }

    [Fact]
    public void Rejects_Duplicate_Rule_Ids()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument
            {
                ManagedRuleIds = new[] { RuleId },
                Rules = new[] { Rule(), Rule() },
            },
            new DefenderSettingsDocument(),
            new ExploitProtectionDocument());

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("duplicated", StringComparison.Ordinal));
    }

    [Fact]
    public void Rejects_Non_Guid_Ids()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument
            {
                ManagedRuleIds = new[] { "not-a-guid" },
                Rules = new[]
                {
                    new AsrRuleDefinition { Id = "not-a-guid", Name = "x", Mode = AsrRuleMode.Block },
                },
            },
            new DefenderSettingsDocument(),
            new ExploitProtectionDocument());

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("not a GUID", StringComparison.Ordinal));
    }

    [Fact]
    public void Rejects_Unsupported_Defender_Value()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument(),
            new DefenderSettingsDocument
            {
                Settings = new[] { new DefenderSetting { Name = "PUAProtection", Value = "Nope" } },
            },
            new ExploitProtectionDocument());

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("unsupported value", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Rejects_Duplicate_Defender_Setting()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument(),
            new DefenderSettingsDocument
            {
                Settings = new[]
                {
                    new DefenderSetting { Name = "PUAProtection", Value = "Enabled" },
                    new DefenderSetting { Name = "PUAProtection", Value = "Disabled" },
                },
            },
            new ExploitProtectionDocument());

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("duplicated", StringComparison.Ordinal));
    }

    [Fact]
    public void Rejects_Unknown_Mitigation()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument(),
            new DefenderSettingsDocument(),
            new ExploitProtectionDocument
            {
                Mitigations = new[]
                {
                    new ProcessMitigationSetting { Name = "SEHOP", Enabled = true },
                },
            });

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("unknown mitigation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Rejects_Duplicate_Mitigation()
    {
        var settings = new SecuritySettings(
            new AsrRulesDocument(),
            new DefenderSettingsDocument(),
            new ExploitProtectionDocument
            {
                Mitigations = new[]
                {
                    new ProcessMitigationSetting { Name = ProcessMitigationSetting.Cfg, Enabled = true },
                    new ProcessMitigationSetting { Name = ProcessMitigationSetting.Cfg, Enabled = false },
                },
            });

        Assert.Contains(
            SecurityValidator.Validate(settings),
            error => error.Contains("duplicated", StringComparison.Ordinal));
    }

    private static SecuritySettings Settings() => new(
        new AsrRulesDocument
        {
            ManagedRuleIds = new[] { RuleId },
            Rules = new[] { Rule() },
        },
        new DefenderSettingsDocument
        {
            Settings = new[] { new DefenderSetting { Name = "PUAProtection", Value = "Enabled" } },
        },
        new ExploitProtectionDocument
        {
            Mitigations = new[]
            {
                new ProcessMitigationSetting { Name = ProcessMitigationSetting.Cfg, Enabled = true },
            },
        });

    private static AsrRuleDefinition Rule() => new()
    {
        Id = RuleId,
        Name = "Test rule",
        Mode = AsrRuleMode.Block,
    };
}
