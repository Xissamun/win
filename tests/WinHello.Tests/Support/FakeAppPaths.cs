using WinHello.Core.Abstractions;

namespace WinHello.Tests.Support;

/// <summary>Temporary application directories for tests.</summary>
internal sealed class FakeAppPaths : IAppPaths, IDisposable
{
    public FakeAppPaths()
    {
        RootDirectory = Path.Combine(
            Path.GetTempPath(),
            "winhello-tests",
            Guid.NewGuid().ToString("N"));

        StateDirectory = Path.Combine(RootDirectory, "state");
        LogDirectory = Path.Combine(RootDirectory, "logs");
        CacheDirectory = Path.Combine(RootDirectory, "cache");

        Directory.CreateDirectory(StateDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(CacheDirectory);
    }

    public string RootDirectory { get; }

    public string StateDirectory { get; }

    public string LogDirectory { get; }

    public string CacheDirectory { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(RootDirectory))
            {
                Directory.Delete(RootDirectory, recursive: true);
            }
        }
        catch
        {
            // Best effort cleanup.
        }
    }
}
