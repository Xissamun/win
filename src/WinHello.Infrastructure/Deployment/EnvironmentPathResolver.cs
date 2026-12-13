using WinHello.Core.Deployment;

namespace WinHello.Infrastructure.Deployment;

/// <summary>Expands <c>%VARIABLE%</c> segments using the current user environment.</summary>
public sealed class EnvironmentPathResolver : IPathResolver
{
    public string Expand(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var expanded = path.Replace("%DOCUMENTS%", documents, StringComparison.OrdinalIgnoreCase);
        return Environment.ExpandEnvironmentVariables(expanded);
    }

    public string Combine(string left, string right)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(left);
        ArgumentException.ThrowIfNullOrWhiteSpace(right);
        return Path.GetFullPath(Path.Combine(left, right));
    }
}
