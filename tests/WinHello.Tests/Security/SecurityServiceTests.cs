using WinHello.Core.Security;
using WinHello.Tests.Support;

namespace WinHello.Tests.Security;

public sealed class SecurityServiceTests
{
    private const string ManagedId = "9e6c4e1f-7d60-472d-ba1a-a39ef669e4b2";
    private const string UnrelatedId = "11111111-1111-1111-1111-111111111111";

    [Fact]
    public async Task Plan_Reports_Changes_And_Preserves_Unrelated_Rules()
    {
        var (service, defender, _, _, _) = Create();

        var plan = await service.PlanAsync(Settings());

        Assert.True(plan.DefenderAvailable);
        Assert.True(plan.CanApply);
        Assert.True(plan.HasChanges);
        Assert.Contains(
            plan.Items,
            item => item.Area == SecurityArea.AttackSurfaceReduction &&
                    item.Subject == "Test rule" &&
                    item.NeedsChange);

        Assert.DoesNotContain(
            plan.Items,
            item => item.Subject == "Unrelated rule");
    }

    [Fact]
    public async Task Apply_Writes_All_Areas_And_Creates_Snapshot()
    {
        var (service, defender, mitigations, restore, state) = Create();

        var result = await service.ApplyAsync(Settings());

        Assert.True(result.Succeeded);
        Assert.True(result.RestorePointCreated);
        Assert.Equal(1, result.AsrApplied);
        Assert.Equal(1, result.DefenderApplied);
        Assert.Equal(1, result.MitigationsApplied);
        Assert.Empty(result.Issues);
        Assert.Equal(1, restore.CreateCalls);

        var rules = await defender.GetAsrRulesAsync();
        Assert.Equal(1, rules.Single(rule => rule.Id == ManagedId).Action);
        Assert.Equal(1, rules.Single(rule => rule.Id == UnrelatedId).Action);

        var preferences = await defender.GetPreferencesAsync(new[] { "PUAProtection" });
        Assert.Equal(1, preferences["PUAProtection"]);

        var mitigationsNow = await mitigations.GetSystemMitigationsAsync(
            new[] { ProcessMitigationSetting.Cfg });
        Assert.Equal(1, mitigationsNow[ProcessMitigationSetting.Cfg]);

        var snapshot = await service.GetSnapshotAsync();
        Assert.NotNull(snapshot);
        Assert.Contains(ManagedId, snapshot!.ManagedRuleIds);
        Assert.Equal(0, snapshot.AsrRules.Single(rule => rule.Id == ManagedId).Action);
        Assert.Equal(0, snapshot.DefenderPreferences.Single().Value);
        Assert.Equal(0, snapshot.Mitigations.Single().Value);
    }

    [Fact]
    public async Task Apply_Aborts_When_Restore_Point_Fails()
    {
        var (service, defender, mitigations, restore, state) = Create();
        restore.CanCreate = false;

        var result = await service.ApplyAsync(Settings());

        Assert.False(result.Succeeded);
        Assert.False(result.RestorePointCreated);
        Assert.Equal(0, defender.AddCalls);
        Assert.Equal(0, defender.SetPreferenceCalls);
        Assert.Equal(0, mitigations.SetCalls);
        Assert.Null(await service.GetSnapshotAsync());
        Assert.Contains(result.Issues, issue => issue.Area == SecurityArea.RestorePoint);
    }

    [Fact]
    public async Task Apply_Does_Not_Overwrite_Original_Snapshot()
    {
        var (service, defender, _, _, _) = Create();

        await service.ApplyAsync(Settings(AsrRuleMode.Block));
        await service.ApplyAsync(Settings(AsrRuleMode.Audit));

        var snapshot = await service.GetSnapshotAsync();
        Assert.NotNull(snapshot);
        Assert.Equal(0, snapshot!.AsrRules.Single(rule => rule.Id == ManagedId).Action);

        await service.RevertAsync();

        var rules = await defender.GetAsrRulesAsync();
        Assert.Equal(0, rules.Single(rule => rule.Id == ManagedId).Action);
    }

    [Fact]
    public async Task Revert_Restores_Values_And_Keeps_Unrelated_Rules()
    {
        var (service, defender, mitigations, _, _) = Create();

        await service.ApplyAsync(Settings());
        var result = await service.RevertAsync();

        Assert.True(result.Succeeded);
        Assert.True(result.SnapshotFound);
        Assert.Equal(1, result.AsrRestored);
        Assert.Equal(1, result.DefenderRestored);
        Assert.Equal(1, result.MitigationsRestored);

        var rules = await defender.GetAsrRulesAsync();
        Assert.Equal(0, rules.Single(rule => rule.Id == ManagedId).Action);
        Assert.Equal(1, rules.Single(rule => rule.Id == UnrelatedId).Action);

        var preferences = await defender.GetPreferencesAsync(new[] { "PUAProtection" });
        Assert.Equal(0, preferences["PUAProtection"]);

        var mitigationsNow = await mitigations.GetSystemMitigationsAsync(
            new[] { ProcessMitigationSetting.Cfg });
        Assert.Equal(0, mitigationsNow[ProcessMitigationSetting.Cfg]);

        Assert.Null(await service.GetSnapshotAsync());
    }

    [Fact]
    public async Task Revert_Without_Snapshot_Fails()
    {
        var (service, defender, _, _, _) = Create();

        var result = await service.RevertAsync();

        Assert.False(result.Succeeded);
        Assert.False(result.SnapshotFound);
        Assert.Equal(0, defender.AddCalls);
    }

    [Fact]
    public async Task Apply_Records_Partial_Failures_And_Keeps_Snapshot()
    {
        var (service, defender, _, _, state) = Create();
        defender.FailAddRuleIds.Add(ManagedId);

        var result = await service.ApplyAsync(Settings());

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Issues);
        Assert.NotNull(await service.GetSnapshotAsync());
    }

    [Fact]
    public async Task Apply_Warns_When_Tamper_Protection_Is_Enabled()
    {
        var (service, defender, _, _, _) = Create();
        defender.TamperProtection = true;

        var result = await service.ApplyAsync(Settings());

        Assert.True(result.Succeeded);
        Assert.Contains(
            result.Warnings,
            warning => warning.Contains("Tamper Protection", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Apply_Rejects_Invalid_Configuration_Before_Restore_Point()
    {
        var (service, _, _, restore, _) = Create();

        var invalid = new SecuritySettings(
            new AsrRulesDocument
            {
                ManagedRuleIds = Array.Empty<string>(),
                Rules = new[] { new AsrRuleDefinition
                {
                    Id = ManagedId,
                    Name = "Broken",
                    Mode = AsrRuleMode.Block,
                } },
            },
            new DefenderSettingsDocument(),
            new ExploitProtectionDocument());

        var result = await service.ApplyAsync(invalid);

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Issues);
        Assert.Equal(0, restore.CreateCalls);
    }

    [Fact]
    public async Task Verify_Reports_Success_After_Apply()
    {
        var (service, _, _, _, _) = Create();
        await service.ApplyAsync(Settings());

        var verification = await service.VerifyAsync(Settings());

        Assert.True(verification.Succeeded);
        Assert.All(verification.Items, item => Assert.True(item.Ok));
    }

    [Fact]
    public async Task Verify_Reports_Mismatch_For_Missing_Value()
    {
        var (service, _, _, _, _) = Create();

        var verification = await service.VerifyAsync(Settings());

        Assert.False(verification.Succeeded);
        Assert.Contains(verification.Items, item => !item.Ok);
    }

    [Fact]
    public async Task Apply_Reports_Unavailable_Defender()
    {
        var (service, defender, _, restore, _) = Create();
        defender.Available = false;

        var result = await service.ApplyAsync(Settings());

        Assert.False(result.Succeeded);
        Assert.Equal(0, restore.CreateCalls);
    }

    private static (
        SecurityService Service,
        FakeDefenderProvider Defender,
        FakeProcessMitigationProvider Mitigations,
        FakeRestorePointService Restore,
        InMemoryStateStore State) Create()
    {
        var defender = new FakeDefenderProvider()
            .SeedRule(ManagedId, 0)
            .SeedRule(UnrelatedId, 1)
            .SeedPreference("PUAProtection", 0);

        var mitigations = new FakeProcessMitigationProvider()
            .Seed(ProcessMitigationSetting.Cfg, 0);

        var restore = new FakeRestorePointService();
        var state = new InMemoryStateStore();

        return (
            new SecurityService(defender, mitigations, restore, state),
            defender,
            mitigations,
            restore,
            state);
    }

    private static SecuritySettings Settings(AsrRuleMode mode = AsrRuleMode.Block) => new(
        new AsrRulesDocument
        {
            DefaultMode = AsrRuleMode.Block,
            ManagedRuleIds = new[] { ManagedId },
            Rules = new[]
            {
                new AsrRuleDefinition
                {
                    Id = ManagedId,
                    Name = "Test rule",
                    Mode = mode,
                },
            },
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
}
