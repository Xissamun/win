using System.Text.Json;
using WinHello.Core.Abstractions;
using WinHello.Core.Json;

namespace WinHello.Infrastructure.Security;

/// <summary>Runs Windows PowerShell scripts and parses their JSON output.</summary>
public sealed class PowerShellExecutor
{
    private readonly IProcessRunner _runner;

    public PowerShellExecutor(IProcessRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public async Task<string> RunAsync(
        string script,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(script);

        // Windows PowerShell writes console output in the OEM code page by default.
        // Force UTF-8 so Russian diagnostics survive the pipe to ProcessRunner.
        var wrappedScript =
            "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8" +
            Environment.NewLine +
            script;

        var result = await _runner.RunAsync(
            new ProcessRequest
            {
                FileName = ResolvePowerShell(),
                Arguments = new[]
                {
                    "-NoProfile",
                    "-NonInteractive",
                    "-ExecutionPolicy",
                    "Bypass",
                    "-Command",
                    wrappedScript,
                },
                Timeout = timeout ?? TimeSpan.FromMinutes(2),
            },
            cancellationToken).ConfigureAwait(false);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"PowerShell завершился с кодом {result.ExitCode}: " +
                $"{result.StandardError.Trim()} {result.StandardOutput.Trim()}".Trim());
        }

        return result.StandardOutput.Trim();
    }

    public async Task<T> RunJsonAsync<T>(
        string script,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var output = await RunAsync(script, timeout, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize<T>(output, JsonDefaults.Options)
                ?? throw new InvalidOperationException("PowerShell вернул пустой JSON.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Не удалось разобрать ответ PowerShell: {ex.Message}. Вывод: {output}",
                ex);
        }
    }

    /// <summary>Escapes a value for use inside a PowerShell single-quoted string.</summary>
    public static string Quote(string value) =>
        $"'{value.Replace("'", "''", StringComparison.Ordinal)}'";

    private static string ResolvePowerShell()
    {
        var candidate = Path.Combine(
            Environment.SystemDirectory,
            "WindowsPowerShell",
            "v1.0",
            "powershell.exe");

        return File.Exists(candidate) ? candidate : "powershell.exe";
    }
}
