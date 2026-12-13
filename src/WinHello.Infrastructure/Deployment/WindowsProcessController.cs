using System.Diagnostics;
using WinHello.Core.Deployment;

namespace WinHello.Infrastructure.Deployment;

/// <summary>Closes user processes that lock managed configuration files.</summary>
public sealed class WindowsProcessController : IProcessController
{
    public IReadOnlyList<string> FindRunning(IReadOnlyList<string> processNames)
    {
        ArgumentNullException.ThrowIfNull(processNames);

        var running = new List<string>();
        foreach (var name in processNames)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var processName = Path.GetFileNameWithoutExtension(name);
            if (Process.GetProcessesByName(processName).Length > 0)
            {
                running.Add(processName);
            }
        }

        return running;
    }

    public int Close(IReadOnlyList<string> processNames)
    {
        ArgumentNullException.ThrowIfNull(processNames);

        var closed = 0;
        foreach (var name in processNames)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var processName = Path.GetFileNameWithoutExtension(name);
            foreach (var process in Process.GetProcessesByName(processName))
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == Environment.ProcessId)
                        {
                            continue;
                        }

                        process.CloseMainWindow();
                        if (!process.WaitForExit(3000))
                        {
                            process.Kill(entireProcessTree: true);
                        }

                        closed++;
                    }
                    catch
                    {
                        // Process may have exited or be protected; the file write will
                        // report the real error if the lock remains.
                    }
                }
            }
        }

        return closed;
    }
}
