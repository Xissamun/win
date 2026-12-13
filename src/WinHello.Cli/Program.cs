using System.Text;
using Microsoft.Extensions.DependencyInjection;
using WinHello.Cli.Commands;
using WinHello.Core.Abstractions;
using WinHello.Infrastructure.DependencyInjection;
using WinHello.Infrastructure.Logging;

Console.OutputEncoding = Encoding.UTF8;

var services = new ServiceCollection();
services.AddWinHelloCore();
services.AddWinHelloTweaks();
services.AddWinHelloSecurity();
services.AddWinHelloDeployment();
services.AddSingleton<ILogSink, ConsoleLogSink>();

using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<IAppLogger>();

var command = args.Length == 0 ? "help" : args[0].ToLowerInvariant();

try
{
    return command switch
    {
        "help" or "-h" or "--help" => HelpCommand.Run(),
        "version" or "-v" or "--version" => VersionCommand.Run(),
        "doctor" => await DoctorCommand.RunAsync(provider),
        "tweaks" => await TweaksCommand.RunAsync(args, provider),
        "security" => await SecurityCommand.RunAsync(args, provider),
        "asr" => AsrCommand.Run(args, provider),
        "defender" => await DefenderCommand.RunAsync(args, provider),
        "configs" => await ConfigsCommand.RunAsync(args, provider),
        "git" => await GitCommand.RunAsync(args, provider),
        "software" => await SoftwareCommand.RunAsync(args, provider),
        "maintenance" => await MaintenanceCommand.RunAsync(args, provider),
        _ => Unknown(command),
    };
}
catch (Exception ex)
{
    logger.Error($"Command '{command}' failed.", ex);
    return 1;
}

int Unknown(string name)
{
    logger.Error($"Unknown command '{name}'. Run 'winhello help'.");
    return 2;
}
