using System.Text.Json;
using WinHello.Core.Json;
using WinHello.Core.Security;

namespace WinHello.Infrastructure.Security;

/// <summary>Microsoft Defender access through the Defender PowerShell module.</summary>
public sealed class WindowsDefenderProvider : IDefenderProvider
{
    private static readonly int[] AllowedActions = { 0, 1, 2, 5, 6 };

    private readonly PowerShellExecutor _shell;

    public WindowsDefenderProvider(PowerShellExecutor shell)
    {
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        var output = await _shell.RunAsync(
            "if (Get-Command Get-MpPreference -ErrorAction SilentlyContinue) { 'true' } else { 'false' }",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return string.Equals(output.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<bool> IsTamperProtectionEnabledAsync(
        CancellationToken cancellationToken = default)
    {
        var output = await _shell.RunAsync(
            "$s = Get-MpComputerStatus -ErrorAction Stop; " +
            "if ($s.IsTamperProtected) { 'true' } else { 'false' }",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return string.Equals(output.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<AsrRuleState>> GetAsrRulesAsync(
        CancellationToken cancellationToken = default)
    {
        const string script = """
            $p = Get-MpPreference -ErrorAction Stop
            $ids = @($p.AttackSurfaceReductionRules_Ids)
            $actions = @($p.AttackSurfaceReductionRules_Actions)
            $count = [Math]::Min($ids.Count, $actions.Count)
            $rules = @()
            for ($i = 0; $i -lt $count; $i++) {
                $rules += [pscustomobject]@{ Id = [string]$ids[$i]; Action = [int]$actions[$i] }
            }
            ConvertTo-Json -InputObject @($rules) -Depth 4 -Compress
            """;

        var rules = await _shell
            .RunJsonAsync<List<AsrRuleDto>>(script, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return rules.Select(rule => new AsrRuleState(rule.Id, rule.Action)).ToList();
    }

    public async Task<IReadOnlyDictionary<string, int>> GetPreferencesAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(names);

        foreach (var name in names)
        {
            if (!DefenderValueMapping.IsSupportedName(name))
            {
                throw new ArgumentOutOfRangeException(nameof(names), name, "Unsupported Defender setting.");
            }
        }

        if (names.Count == 0)
        {
            return new Dictionary<string, int>();
        }

        var assignments = string.Join(
            Environment.NewLine,
            names.Select(name => $"$o['{name}'] = [int]$p.{name}"));

        var script = $$"""
            $p = Get-MpPreference -ErrorAction Stop
            $o = [ordered]@{}
            {{assignments}}
            $o | ConvertTo-Json -Compress
            """;

        return await _shell
            .RunJsonAsync<Dictionary<string, int>>(script, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task RemoveAsrRulesAsync(
        IReadOnlyList<string> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0)
        {
            return;
        }

        foreach (var id in ids)
        {
            EnsureGuid(id);
        }

        var list = string.Join(", ", ids.Select(id => PowerShellExecutor.Quote(id)));

        // Removing a rule that was never configured can throw; only touch rules
        // that Defender reports as present.
        var script = $$"""
            $p = Get-MpPreference -ErrorAction Stop
            $present = @($p.AttackSurfaceReductionRules_Ids)
            $requested = @({{list}})
            $toRemove = @($requested | Where-Object { $present -contains $_ })
            if ($toRemove.Count -gt 0) {
                Remove-MpPreference -AttackSurfaceReductionRules_Ids $toRemove -ErrorAction Stop
            }
            """;

        await _shell.RunAsync(script, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task AddAsrRuleAsync(
        string id,
        int action,
        CancellationToken cancellationToken = default)
    {
        EnsureGuid(id);
        if (!AllowedActions.Contains(action))
        {
            throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "Unsupported ASR action value.");
        }

        var script =
            $"Add-MpPreference -AttackSurfaceReductionRules_Ids " +
            $"{PowerShellExecutor.Quote(id)} -AttackSurfaceReductionRules_Actions {action} " +
            "-ErrorAction Stop";

        await _shell.RunAsync(script, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task SetPreferenceAsync(
        string name,
        int value,
        CancellationToken cancellationToken = default)
    {
        if (!DefenderValueMapping.IsSupportedName(name))
        {
            throw new ArgumentOutOfRangeException(nameof(name), name, "Unsupported Defender setting.");
        }

        var script = $"Set-MpPreference -{name} {value} -ErrorAction Stop";
        await _shell.RunAsync(script, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private static void EnsureGuid(string id)
    {
        if (!Guid.TryParse(id, out _))
        {
            throw new FormatException($"'{id}' is not a valid ASR rule GUID.");
        }
    }

    private sealed record AsrRuleDto(string Id, int Action);
}
