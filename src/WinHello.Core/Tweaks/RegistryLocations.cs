namespace WinHello.Core.Tweaks;

/// <summary>Registry key location parsed from a tweak's <c>registry</c> string.</summary>
public readonly record struct RegistryKeyPath(RegistryRoot Root, RegistryViewEx View, string Path);

/// <summary>Full address of a registry value: key location plus value name.</summary>
/// <param name="ValueName">Value name; <see langword="null"/> or empty means the default value.</param>
public readonly record struct RegistryValueAddress(
    RegistryRoot Root,
    RegistryViewEx View,
    string KeyPath,
    string? ValueName);
