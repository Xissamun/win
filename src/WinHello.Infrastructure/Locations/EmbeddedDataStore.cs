namespace WinHello.Infrastructure.Locations;

/// <summary>
/// Публичные JSON-данные, встроенные в сборку. Используется, когда рядом с
/// исполняемым файлом нет каталога <c>data/</c> (автономная single-file сборка).
/// </summary>
public static class EmbeddedDataStore
{
    private const string Prefix = "WinHello.Data/";
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Resources = new(BuildIndex);
    private static readonly object ExtractionLock = new();

    /// <summary>Относительные пути встроенных файлов (например, <c>manifest.json</c>, <c>schema/tweaks.schema.json</c>).</summary>
    public static IReadOnlyList<string> RelativePaths =>
        Resources.Value.Keys.Order(StringComparer.Ordinal).ToArray();

    /// <summary>Каталог по умолчанию для распакованных данных.</summary>
    public static string DefaultRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WinHello");

    /// <summary>Проверяет, встроен ли файл с указанным относительным путём.</summary>
    public static bool Contains(string relativePath) =>
        Resources.Value.ContainsKey(Normalize(relativePath));

    /// <summary>
    /// Распаковывает встроенные данные в <c>&lt;root&gt;\data</c> и возвращает
    /// путь к каталогу <c>data</c>. Неизменившиеся файлы не перезаписываются.
    /// </summary>
    public static string Extract(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        var root = Path.GetFullPath(rootDirectory);
        var dataRoot = Path.GetFullPath(Path.Combine(root, "data"));
        var dataPrefix = dataRoot + Path.DirectorySeparatorChar;

        lock (ExtractionLock)
        {
            Directory.CreateDirectory(dataRoot);

            foreach (var (relativePath, resourceName) in Resources.Value)
            {
                var target = Path.GetFullPath(
                    Path.Combine(dataRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));

                if (!target.StartsWith(dataPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Встроенный ресурс выходит за пределы каталога data: {relativePath}");
                }

                WriteIfChanged(resourceName, target);
            }
        }

        return dataRoot;
    }

    /// <summary>Распаковывает данные в профиль пользователя и возвращает каталог данных.</summary>
    public static string ExtractToLocalAppData() => Extract(DefaultRoot);

    /// <summary>
    /// Разрешает путь вида <c>data/&lt;file&gt;</c> во встроенных данных.
    /// Возвращает <see langword="false"/>, если файл не встроен.
    /// </summary>
    public static bool TryResolveEmbeddedFile(string relativePath, out string extractedPath)
    {
        extractedPath = string.Empty;

        var normalized = Normalize(relativePath);
        const string dataPrefix = "data/";
        if (!normalized.StartsWith(dataPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var resourcePath = normalized[dataPrefix.Length..];
        if (!Resources.Value.ContainsKey(resourcePath))
        {
            return false;
        }

        var dataRoot = ExtractToLocalAppData();
        extractedPath = Path.Combine(
            dataRoot,
            resourcePath.Replace('/', Path.DirectorySeparatorChar));
        return true;
    }

    private static void WriteIfChanged(string resourceName, string target)
    {
        var assembly = typeof(EmbeddedDataStore).Assembly;
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Встроенный ресурс не найден: {resourceName}");

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        var content = buffer.ToArray();

        if (File.Exists(target))
        {
            try
            {
                if (File.ReadAllBytes(target).AsSpan().SequenceEqual(content))
                {
                    return;
                }
            }
            catch (IOException)
            {
                // Не удалось прочитать — просто перезапишем.
            }
        }

        var directory = Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(target, content);
    }

    private static IReadOnlyDictionary<string, string> BuildIndex()
    {
        var assembly = typeof(EmbeddedDataStore).Assembly;
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var relativePath = Normalize(name[Prefix.Length..]);
            if (relativePath.Length > 0)
            {
                index[relativePath] = name;
            }
        }

        return index;
    }

    private static string Normalize(string relativePath) =>
        relativePath.Replace('\\', '/').TrimStart('/');
}
