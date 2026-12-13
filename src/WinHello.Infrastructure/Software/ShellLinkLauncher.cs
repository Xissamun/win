using System.Diagnostics;
using WinHello.Core.Software;

namespace WinHello.Infrastructure.Software;

/// <summary>Opens URLs and local files with the default shell handler.</summary>
public sealed class ShellLinkLauncher : ILinkLauncher
{
    public void Open(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);

        Process.Start(new ProcessStartInfo
        {
            FileName = target,
            UseShellExecute = true,
        });
    }
}
