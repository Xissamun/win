using WinHello.Core.Security;

namespace WinHello.Tests.Support;

/// <summary>In-memory Defender fake; never touches the real system.</summary>
internal sealed class FakeDefenderProvider : IDefenderProvider
{
    private readonly Dictionary<string, int> _rules = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _preferences = new(StringComparer.OrdinalIgnoreCase);

    public bool Available { get; set; } = true;

    public bool TamperProtection { get; set; }

    public HashSet<string> FailAddRuleIds { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> FailPreferenceNames { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int RemoveCalls { get; private set; }

    public int AddCalls { get; private set; }

    public int SetPreferenceCalls { get; private set; }

    public FakeDefenderProvider SeedRule(string id, int action)
    {
        _rules[id] = action;
        return this;
    }

    public FakeDefenderProvider SeedPreference(string name, int value)
    {
        _preferences[name] = value;
        return this;
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Available);

    public Task<bool> IsTamperProtectionEnabledAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(TamperProtection);

    public Task<IReadOnlyList<AsrRuleState>> GetAsrRulesAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AsrRuleState>>(
            _rules.Select(pair => new AsrRuleState(pair.Key, pair.Value)).ToList());

    public Task<IReadOnlyDictionary<string, int>> GetPreferencesAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            if (_preferences.TryGetValue(name, out var value))
            {
                result[name] = value;
            }
        }

        return Task.FromResult<IReadOnlyDictionary<string, int>>(result);
    }

    public Task RemoveAsrRulesAsync(
        IReadOnlyList<string> ids,
        CancellationToken cancellationToken = default)
    {
        RemoveCalls++;
        foreach (var id in ids)
        {
            _rules.Remove(id);
        }

        return Task.CompletedTask;
    }

    public Task AddAsrRuleAsync(
        string id,
        int action,
        CancellationToken cancellationToken = default)
    {
        AddCalls++;
        if (FailAddRuleIds.Contains(id))
        {
            throw new InvalidOperationException($"Fake failure for {id}");
        }

        _rules[id] = action;
        return Task.CompletedTask;
    }

    public Task SetPreferenceAsync(
        string name,
        int value,
        CancellationToken cancellationToken = default)
    {
        SetPreferenceCalls++;
        if (FailPreferenceNames.Contains(name))
        {
            throw new InvalidOperationException($"Fake failure for {name}");
        }

        _preferences[name] = value;
        return Task.CompletedTask;
    }
}
