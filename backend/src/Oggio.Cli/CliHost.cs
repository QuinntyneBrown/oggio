using System.Reflection;
namespace Oggio.Cli;

/// <summary>Reads the command line before anything connects to a database or signs in.</summary>
public static class CliHost
{
    public static string Version { get; } = typeof(CliHost).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public static int Run(string[] args, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        if (args is ["--version"])
        {
            output.WriteLine(Version);
            return ExitCodes.Success;
        }
        if (args is ["--help"] or ["events", "--help"])
        {
            output.Write(CommandDefinition.Help());
            return ExitCodes.Success;
        }
        var name = string.Join(' ', args.Take(2));
        var command = CommandDefinition.All.FirstOrDefault(c => c.Name == name);
        if (command == null) return Usage(error, "Choose a command: events export, events validate or events import.");
        if (args is [_, _, "--help"])
        {
            output.Write(CommandDefinition.Help(command.Name));
            return ExitCodes.Success;
        }
        var seen = new HashSet<string>();
        for (var at = 2; at < args.Length; at++)
        {
            var flag = args[at];
            var takesValue = command.Values.Contains(flag);
            // Unknown words may hold a secret, so the message never repeats them.
            if (!takesValue && !command.Switches.Contains(flag))
                return Usage(error, $"og {command.Name} does not accept argument {at - 1}.");
            if (!seen.Add(flag)) return Usage(error, $"Use {flag} once.");
            if (takesValue && (++at >= args.Length || args[at].StartsWith("--", StringComparison.Ordinal)))
                return Usage(error, $"{flag} needs a value.");
        }
        error.WriteLine($"og {command.Name} is not available in this version yet.");
        return ExitCodes.Failed;
    }

    private static int Usage(TextWriter error, string message)
    {
        error.WriteLine(message);
        error.WriteLine("Run og --help for commands and examples.");
        return ExitCodes.Usage;
    }
}
