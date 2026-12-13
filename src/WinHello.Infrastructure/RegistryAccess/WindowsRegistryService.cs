using Microsoft.Win32;
using WinHello.Core.Tweaks;

namespace WinHello.Infrastructure.RegistryAccess;

/// <summary>Real Windows registry access used by the tweak engine.</summary>
public sealed class WindowsRegistryService : IRegistryService
{
    public RegistryValueData? ReadValue(RegistryValueAddress address)
    {
        using var baseKey = RegistryKey.OpenBaseKey(MapHive(address.Root), MapView(address.View));
        using var key = baseKey.OpenSubKey(address.KeyPath, writable: false);
        if (key is null)
        {
            return null;
        }

        var name = NormalizeName(address.ValueName);
        var rawValue = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (rawValue is null)
        {
            return null;
        }

        var kind = key.GetValueKind(name);
        return new RegistryValueData(MapValueKind(kind), rawValue);
    }

    public void WriteValue(RegistryValueAddress address, RegistryValueData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        using var baseKey = RegistryKey.OpenBaseKey(MapHive(address.Root), MapView(address.View));
        using var key = baseKey.CreateSubKey(address.KeyPath, writable: true)
            ?? throw new InvalidOperationException(
                $"Could not open or create registry key '{address.KeyPath}'.");

        key.SetValue(NormalizeName(address.ValueName), data.Value, MapValueKind(data.Kind));
    }

    public void DeleteValue(RegistryValueAddress address)
    {
        using var baseKey = RegistryKey.OpenBaseKey(MapHive(address.Root), MapView(address.View));
        using var key = baseKey.OpenSubKey(address.KeyPath, writable: true);
        if (key is null)
        {
            return;
        }

        key.DeleteValue(NormalizeName(address.ValueName), throwOnMissingValue: false);
    }

    /// <summary>The default registry value is addressed by the empty name.</summary>
    private static string NormalizeName(string? valueName) => valueName ?? string.Empty;

    private static RegistryHive MapHive(RegistryRoot root) => root switch
    {
        RegistryRoot.Hkcr => RegistryHive.ClassesRoot,
        RegistryRoot.Hkcu => RegistryHive.CurrentUser,
        RegistryRoot.Hklm => RegistryHive.LocalMachine,
        RegistryRoot.Hku => RegistryHive.Users,
        RegistryRoot.Hkcc => RegistryHive.CurrentConfig,
        _ => throw new ArgumentOutOfRangeException(nameof(root), root, "Unsupported registry root."),
    };

    private static RegistryView MapView(RegistryViewEx view) => view switch
    {
        RegistryViewEx.Default => RegistryView.Default,
        RegistryViewEx.Registry32 => RegistryView.Registry32,
        RegistryViewEx.Registry64 => RegistryView.Registry64,
        _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unsupported registry view."),
    };

    private static TweakValueKind MapValueKind(RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.DWord => TweakValueKind.Dword,
        RegistryValueKind.QWord => TweakValueKind.Qword,
        RegistryValueKind.String => TweakValueKind.String,
        RegistryValueKind.ExpandString => TweakValueKind.ExpandString,
        RegistryValueKind.MultiString => TweakValueKind.MultiString,
        RegistryValueKind.Binary => TweakValueKind.Binary,
        _ => throw new NotSupportedException($"Unsupported registry value kind '{kind}'."),
    };

    private static RegistryValueKind MapValueKind(TweakValueKind kind) => kind switch
    {
        TweakValueKind.Dword => RegistryValueKind.DWord,
        TweakValueKind.Qword => RegistryValueKind.QWord,
        TweakValueKind.String => RegistryValueKind.String,
        TweakValueKind.ExpandString => RegistryValueKind.ExpandString,
        TweakValueKind.MultiString => RegistryValueKind.MultiString,
        TweakValueKind.Binary => RegistryValueKind.Binary,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported tweak value kind."),
    };
}
