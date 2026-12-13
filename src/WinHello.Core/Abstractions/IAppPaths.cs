namespace WinHello.Core.Abstractions;

/// <summary>Well-known directories used by the application.</summary>
public interface IAppPaths
{
    /// <summary>Root of all local application data.</summary>
    string RootDirectory { get; }

    /// <summary>Persisted key/value state (journals, caches, settings).</summary>
    string StateDirectory { get; }

    /// <summary>Rolling log files.</summary>
    string LogDirectory { get; }

    /// <summary>Downloaded public data and package artifacts.</summary>
    string CacheDirectory { get; }
}
