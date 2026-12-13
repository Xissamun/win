using WinHello.Core.Security;

namespace WinHello.Tests.Support;

/// <summary>In-memory exploit protection fake.</summary>
internal sealed class FakeProcessMitigationProvider : IProcessMitigationProvider
{
    private readonly Dictionary<string, int> _values = new(StringComparer.OrdinalIgnoreCase);

    public bool FailSet { get; set; }

    public int SetCalls { get; private set; }

    public FakeProcessMitigationProvider Seed(string name, int value)
    {
        _values[name] = value;
        return this;
    }

    public Task<IReadOnlyDictionary<string, int>> GetSystemMitigationsAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            if (_values.TryGetValue(name, out var value))
            {
                result[name] = value;
            }
        }

        return Task.FromResult<IReadOnlyDictionary<string, int>>(result);
    }

    public Task SetSystemMitigationsAsync(
        IReadOnlyDictionary<string, int> desired,
        CancellationToken cancellationToken = default)
    {
        SetCalls++;
        if (FailSet)
        {
            throw new InvalidOperationException("Fake mitigation failure");
        }

        foreach (var pair in desired)
        {
            _values[pair.Key] = pair.Value;
        }

        return Task.CompletedTask;
    }
}
