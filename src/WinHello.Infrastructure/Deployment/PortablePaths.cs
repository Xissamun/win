namespace WinHello.Infrastructure.Deployment;

/// <summary>Converts absolute paths to the <c>%APPDATA%</c> style used by the manifest.</summary>
public static class PortablePaths
{
    /// <summary>
    /// Replaces a known user or system root with its environment token. Unknown
    /// paths are returned as absolute paths.
    /// </summary>
    public static string ToTokenized(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));

        var roots = new (string Token, string Root)[]
        {
            ("%LOCALAPPDATA%", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
            ("%APPDATA%", Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)),
            ("%DOCUMENTS%", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),
            ("%USERPROFILE%", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
            ("%ProgramData%", Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)),
        };

        foreach (var (token, root) in roots)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                continue;
            }

            var normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            if (full.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            {
                return token;
            }

            if (full.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                return token + full[normalizedRoot.Length..];
            }
        }

        return full;
    }
}
