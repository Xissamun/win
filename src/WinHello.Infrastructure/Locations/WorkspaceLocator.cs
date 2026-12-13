namespace WinHello.Infrastructure.Locations;

/// <summary>
/// Locates the repository folders both in a development checkout and in the
/// installed application, where <c>data</c> and <c>configs</c> are copied next to
/// the executable.
/// </summary>
public static class WorkspaceLocator
{
    /// <summary>Finds a file by walking upwards from the executable directory.</summary>
    public static string FindFile(string relativePath, string? explicitPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            var full = Path.GetFullPath(explicitPath);
            if (!File.Exists(full))
            {
                throw new FileNotFoundException($"Файл не найден: {full}");
            }

            return full;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; directory is not null && depth < 8; depth++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        // Автономная single-file сборка: данные лежат внутри WinHello.exe.
        if (EmbeddedDataStore.TryResolveEmbeddedFile(relativePath, out var embedded))
        {
            return embedded;
        }

        throw new FileNotFoundException(
            $"Не удалось найти '{relativePath}'. Укажите путь явно.");
    }

    /// <summary>Finds a directory by walking upwards from the executable directory.</summary>
    public static string FindDirectory(string name, string? explicitPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            var full = Path.GetFullPath(explicitPath);
            if (!Directory.Exists(full))
            {
                throw new DirectoryNotFoundException($"Каталог не найден: {full}");
            }

            return full;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; directory is not null && depth < 8; depth++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, name);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        // Автономная single-file сборка: распаковываем встроенный data/ в профиль.
        if (string.Equals(name, "data", StringComparison.OrdinalIgnoreCase))
        {
            return EmbeddedDataStore.ExtractToLocalAppData();
        }

        throw new DirectoryNotFoundException(
            $"Не удалось найти каталог '{name}'. Укажите путь явно.");
    }

    /// <summary>Finds the git working tree root, or the current directory as a fallback.</summary>
    public static string FindRepositoryRoot(string? explicitPath = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath);
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; directory is not null && depth < 8; depth++, directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return directory.FullName;
            }
        }

        return Environment.CurrentDirectory;
    }
}
