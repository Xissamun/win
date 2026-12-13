namespace WinHello.Core.Tweaks;

/// <summary>Parses registry paths such as <c>HKLM64\Software\Vendor\App</c>.</summary>
public static class RegistryPathParser
{
    public static RegistryKeyPath Parse(string registryPath)
    {
        if (string.IsNullOrWhiteSpace(registryPath))
        {
            throw new FormatException("Registry path must not be empty.");
        }

        var separator = registryPath.IndexOf('\\');
        if (separator <= 0 || separator == registryPath.Length - 1)
        {
            throw new FormatException(
                $"Registry path '{registryPath}' must be '<root>\\<key>'.");
        }

        var head = registryPath[..separator].Trim();
        var path = registryPath[(separator + 1)..].Trim();
        if (path.Length == 0 || path.EndsWith('\\'))
        {
            throw new FormatException($"Registry path '{registryPath}' has an empty or invalid key.");
        }

        var (root, view) = ParseRoot(head);
        return new RegistryKeyPath(root, view, path);
    }

    private static (RegistryRoot Root, RegistryViewEx View) ParseRoot(string head) =>
        head.ToUpperInvariant() switch
        {
            "HKCR" => (RegistryRoot.Hkcr, RegistryViewEx.Default),
            "HKCR32" => (RegistryRoot.Hkcr, RegistryViewEx.Registry32),
            "HKCR64" => (RegistryRoot.Hkcr, RegistryViewEx.Registry64),
            "HKCU" => (RegistryRoot.Hkcu, RegistryViewEx.Default),
            "HKCU32" => (RegistryRoot.Hkcu, RegistryViewEx.Registry32),
            "HKCU64" => (RegistryRoot.Hkcu, RegistryViewEx.Registry64),
            "HKLM" => (RegistryRoot.Hklm, RegistryViewEx.Default),
            "HKLM32" => (RegistryRoot.Hklm, RegistryViewEx.Registry32),
            "HKLM64" => (RegistryRoot.Hklm, RegistryViewEx.Registry64),
            "HKU" => (RegistryRoot.Hku, RegistryViewEx.Default),
            "HKU32" => (RegistryRoot.Hku, RegistryViewEx.Registry32),
            "HKU64" => (RegistryRoot.Hku, RegistryViewEx.Registry64),
            "HKCC" => (RegistryRoot.Hkcc, RegistryViewEx.Default),
            "HKCC32" => (RegistryRoot.Hkcc, RegistryViewEx.Registry32),
            "HKCC64" => (RegistryRoot.Hkcc, RegistryViewEx.Registry64),
            _ => throw new FormatException($"Unsupported registry root '{head}'."),
        };
}
