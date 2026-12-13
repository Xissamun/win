using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Abstractions;

namespace WinHello.Cli.Commands;

internal static class DoctorCommand
{
    public static async Task<int> RunAsync(IServiceProvider provider)
    {
        var logger = provider.GetRequiredService<IAppLogger>();
        var paths = provider.GetRequiredService<IAppPaths>();

        logger.Info("Running environment diagnostics.");

        Console.WriteLine($"OS           : {RuntimeInformation.OSDescription}");
        Console.WriteLine($"Architecture : {RuntimeInformation.OSArchitecture}");
        Console.WriteLine($"Runtime      : {RuntimeInformation.FrameworkDescription}");
        Console.WriteLine($"User         : {Environment.UserName}");
        Console.WriteLine($"Elevated     : {CommandLine.IsElevated()}");
        Console.WriteLine($"Data root    : {paths.RootDirectory}");
        Console.WriteLine($"State dir    : {paths.StateDirectory}");
        Console.WriteLine($"Log dir      : {paths.LogDirectory}");

        var state = provider.GetRequiredService<IStateStore>();
        var probe = new DoctorProbe(Environment.MachineName, DateTimeOffset.Now);
        await state.WriteAsync("doctor-probe", probe);
        var restored = await state.ReadAsync<DoctorProbe>("doctor-probe");
        Console.WriteLine($"State store  : {(restored?.MachineName == probe.MachineName ? "OK" : "FAILED")}");

        var runner = provider.GetRequiredService<IProcessRunner>();
        var result = await runner.RunAsync(new ProcessRequest
        {
            FileName = "cmd.exe",
            Arguments = new[] { "/c", "echo", "process-ok" },
            Timeout = TimeSpan.FromSeconds(10),
        });

        var processOk = result.Succeeded && result.StandardOutput.Contains("process-ok", StringComparison.Ordinal);
        Console.WriteLine($"ProcessRunner: {(processOk ? "OK" : "FAILED")}");

        logger.Info("Diagnostics completed.");
        return processOk ? 0 : 1;
    }
}

internal sealed record DoctorProbe(string MachineName, DateTimeOffset CheckedAt);
