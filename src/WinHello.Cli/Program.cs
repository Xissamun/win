using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Extensions.DependencyInjection;
using WinHello.Core.Abstractions;
using WinHello.Infrastructure.DependencyInjection;
using WinHello.Infrastructure.Logging;

var services = new ServiceCollection();
services.AddWinHelloCore();
services.AddSingleton<ILogSink, ConsoleLogSink>();
using var provider = services.BuildServiceProvider();

var logger = provider.GetRequiredService<IAppLogger>();
var paths = provider.GetRequiredService<IAppPaths>();

var command = args.Length == 0 ? "help" : args[0].ToLowerInvariant();

try
{
    return command switch
    {
        "help" or "-h" or "--help" => Help(),
        "version" or "-v" or "--version" => Version(),
        "doctor" => await DoctorAsync(),
        _ => Unknown(command),
    };
}
catch (Exception ex)
{
    logger.Error($"Command '{command}' failed.", ex);
    return 1;
}

int Help()
{
    Console.WriteLine("WinHello CLI");
    Console.WriteLine();
    Console.WriteLine("Usage: winhello <command>");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  help       Show this help.");
    Console.WriteLine("  version    Print the application version.");
    Console.WriteLine("  doctor     Print environment diagnostics and verify core services.");
    return 0;
}

int Version()
{
    var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
    Console.WriteLine($"WinHello {version}");
    return 0;
}

int Unknown(string name)
{
    logger.Error($"Unknown command '{name}'. Run 'winhello help'.");
    return 2;
}

async Task<int> DoctorAsync()
{
    logger.Info("Running environment diagnostics.");

    Console.WriteLine($"OS           : {RuntimeInformation.OSDescription}");
    Console.WriteLine($"Architecture : {RuntimeInformation.OSArchitecture}");
    Console.WriteLine($"Runtime      : {RuntimeInformation.FrameworkDescription}");
    Console.WriteLine($"User         : {Environment.UserName}");
    Console.WriteLine($"Elevated     : {IsElevated()}");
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

static bool IsElevated()
{
    using var identity = WindowsIdentity.GetCurrent();
    return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
}

internal sealed record DoctorProbe(string MachineName, DateTimeOffset CheckedAt);
