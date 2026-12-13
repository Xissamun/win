namespace WinHello.Cli.Commands;

/// <summary>Resolves a data file relative to the repository, or uses an explicit path.</summary>
internal static class DataFileLocator
{
    public static string Find(string fileName, string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            if (!File.Exists(explicitPath))
            {
                throw new FileNotFoundException($"Data file not found: {explicitPath}");
            }

            return Path.GetFullPath(explicitPath);
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; directory is not null && depth < 8; depth++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "data", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"Could not locate 'data/{fileName}'. Use --file <path>.");
    }
}
