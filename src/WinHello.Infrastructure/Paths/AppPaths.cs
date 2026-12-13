using WinHello.Core.Abstractions;

namespace WinHello.Infrastructure.Paths;

/// <summary>
/// Default <see cref="IAppPaths"/> rooted at <c>%LOCALAPPDATA%\WinHello</c>.
/// A custom root may be supplied by tests or tooling.
/// </summary>
public sealed class AppPaths : IAppPaths
{
    public AppPaths(string? rootDirectory = null)
    {
        RootDirectory = rootDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinHello");

        StateDirectory = Path.Combine(RootDirectory, "state");
        LogDirectory = Path.Combine(RootDirectory, "logs");
        CacheDirectory = Path.Combine(RootDirectory, "cache");

        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(StateDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(CacheDirectory);
    }

    public string RootDirectory { get; }

    public string StateDirectory { get; }

    public string LogDirectory { get; }

    public string CacheDirectory { get; }
}
