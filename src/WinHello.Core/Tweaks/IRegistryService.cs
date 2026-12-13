namespace WinHello.Core.Tweaks;

/// <summary>Reads and writes registry values behind a testable abstraction.</summary>
public interface IRegistryService
{
    /// <returns>The current value, or <see langword="null"/> when it does not exist.</returns>
    RegistryValueData? ReadValue(RegistryValueAddress address);

    void WriteValue(RegistryValueAddress address, RegistryValueData data);

    /// <summary>Deletes the value if present; does nothing otherwise.</summary>
    void DeleteValue(RegistryValueAddress address);
}
