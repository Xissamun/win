using WinHello.Core.Security;
using WinHello.Infrastructure.Security;

namespace WinHello.Tests.Security;

public sealed class SecurityDataTests
{
    private static string DataFile(string name) =>
        Path.Combine(AppContext.BaseDirectory, "data", name);

    [Fact]
    public void Bundled_Security_Configuration_Is_Valid()
    {
        var settings = Load();

        Assert.Empty(SecurityValidator.Validate(settings));
    }

    [Fact]
    public void Bundled_Asr_Contains_All_18_Rules()
    {
        var asr = Load().Asr;

        Assert.Equal(18, asr.Rules.Count);
        Assert.Equal(18, asr.ManagedRuleIds.Count);
        Assert.Equal(
            asr.ManagedRuleIds.Count,
            asr.ManagedRuleIds.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var rule in asr.Rules)
        {
            Assert.True(Guid.TryParse(rule.Id, out _));
            Assert.Contains(rule.Id, asr.ManagedRuleIds, StringComparer.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Bundled_Asr_Uses_Expected_Modes()
    {
        var asr = Load().Asr;

        Assert.Equal(17, asr.Rules.Count(rule => (rule.Mode ?? asr.DefaultMode) == AsrRuleMode.Block));
        Assert.Single(
            asr.Rules,
            rule => rule.Id == "01443614-cd74-433a-b99e-2ecdc07bfc25" &&
                    rule.Mode == AsrRuleMode.Audit);

        Assert.Single(
            asr.Rules,
            rule => rule.Id == "33ddedf1-c6e0-47cb-833e-de6133960387" &&
                    rule.Mode == AsrRuleMode.Block);
    }

    [Fact]
    public void Bundled_Defender_Has_Four_Parameters()
    {
        var defender = Load().Defender;

        Assert.Equal(4, defender.Settings.Count);
        Assert.Equal("Enabled", defender.Settings.Single(s => s.Name == "PUAProtection").Value);
        Assert.Equal(
            "Enabled",
            defender.Settings.Single(s => s.Name == "EnableNetworkProtection").Value);
        Assert.Equal("High", defender.Settings.Single(s => s.Name == "CloudBlockLevel").Value);
        Assert.Equal(
            "SendSafeSamples",
            defender.Settings.Single(s => s.Name == "SubmitSamplesConsent").Value);
    }

    [Fact]
    public void Bundled_Exploit_Protection_Enables_All_Requested_Mitigations()
    {
        var exploit = Load().ExploitProtection;

        Assert.Equal(4, exploit.Mitigations.Count);
        Assert.All(exploit.Mitigations, mitigation => Assert.True(mitigation.Enabled));
        Assert.Equal(
            new[] { "BottomUp", "CFG", "DEP", "ForceRelocateImages" },
            exploit.Mitigations.Select(m => m.Name).OrderBy(name => name, StringComparer.Ordinal));
    }

    private static SecuritySettings Load() =>
        new SecuritySettingsLoader().Load(
            DataFile("asr-rules.json"),
            DataFile("defender.json"),
            DataFile("exploit-protection.json"));
}
