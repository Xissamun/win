using WinHello.Core.Tweaks;

namespace WinHello.Tests.Support;

/// <summary>In-memory registry used by unit tests; never touches the real system.</summary>
internal sealed class FakeRegistryService : IRegistryService
{
    private readonly Dictionary<string, RegistryValueData> _values = new(StringComparer.OrdinalIgnoreCase);

    public Exception? WriteException { get; set; }

    public int WriteCount { get; private set; }

    public int DeleteCount { get; private set; }

    public RegistryValueData? ReadValue(RegistryValueAddress address) =>
        _values.TryGetValue(Key(address), out var value) ? value : null;

    public void WriteValue(RegistryValueAddress address, RegistryValueData data)
    {
        if (WriteException is not null)
        {
            throw WriteException;
        }

        WriteCount++;
        _values[Key(address)] = data;
    }

    public void DeleteValue(RegistryValueAddress address)
    {
        DeleteCount++;
        _values.Remove(Key(address));
    }

    public void Seed(RegistryValueAddress address, RegistryValueData data) =>
        _values[Key(address)] = data;

    private static string Key(RegistryValueAddress address) =>
        $"{address.Root}|{address.View}|{address.KeyPath}|{address.ValueName}";
}
