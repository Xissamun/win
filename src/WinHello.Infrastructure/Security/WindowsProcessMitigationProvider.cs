using WinHello.Core.Security;

namespace WinHello.Infrastructure.Security;

/// <summary>System-wide exploit protection through <c>Set-ProcessMitigation</c>.</summary>
public sealed class WindowsProcessMitigationProvider : IProcessMitigationProvider
{
    private const string Cfg = ProcessMitigationSetting.Cfg;
    private const string Dep = ProcessMitigationSetting.Dep;
    private const string ForceRelocateImages = ProcessMitigationSetting.ForceRelocateImages;
    private const string BottomUp = ProcessMitigationSetting.BottomUp;

    private static readonly IReadOnlyDictionary<string, string> Expressions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Cfg] = "$m.Cfg.Enable",
            [Dep] = "$m.Dep.Enable",
            [ForceRelocateImages] = "$m.Aslr.ForceRelocateImages",
            [BottomUp] = "$m.Aslr.BottomUp",
        };

    private readonly PowerShellExecutor _shell;

    public WindowsProcessMitigationProvider(PowerShellExecutor shell)
    {
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
    }

    public async Task<IReadOnlyDictionary<string, int>> GetSystemMitigationsAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(names);

        foreach (var name in names)
        {
            if (!Expressions.ContainsKey(name))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(names),
                    name,
                    "Unsupported mitigation name.");
            }
        }

        if (names.Count == 0)
        {
            return new Dictionary<string, int>();
        }

        var assignments = string.Join(
            Environment.NewLine,
            names.Select(name => $"$o['{name}'] = [int]{Expressions[name]}"));

        var script = $$"""
            $m = Get-ProcessMitigation -System -ErrorAction Stop
            $o = [ordered]@{}
            {{assignments}}
            $o | ConvertTo-Json -Compress
            """;

        return await _shell
            .RunJsonAsync<Dictionary<string, int>>(script, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task SetSystemMitigationsAsync(
        IReadOnlyDictionary<string, int> desired,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(desired);

        var enable = new List<string>();
        var disable = new List<string>();

        foreach (var pair in desired)
        {
            if (!Expressions.ContainsKey(pair.Key))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(desired),
                    pair.Key,
                    "Unsupported mitigation name.");
            }

            if (pair.Value == 1)
            {
                enable.Add(pair.Key);
            }
            else if (pair.Value == 0)
            {
                disable.Add(pair.Key);
            }
            else
            {
                throw new ArgumentOutOfRangeException(
                    nameof(desired),
                    pair.Value,
                    "Mitigation value must be 0 or 1.");
            }
        }

        var enableList = string.Join(", ", enable.Select(PowerShellExecutor.Quote));
        var disableList = string.Join(", ", disable.Select(PowerShellExecutor.Quote));

        var calls = new List<string> { "$params = @{ System = $true; ErrorAction = 'Stop' }" };
        if (enable.Count > 0)
        {
            calls.Add($"$params['Enable'] = @({enableList})");
        }

        if (disable.Count > 0)
        {
            calls.Add($"$params['Disable'] = @({disableList})");
        }

        calls.Add("Set-ProcessMitigation @params");
        var script = string.Join(Environment.NewLine, calls);

        await _shell.RunAsync(script, cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}
