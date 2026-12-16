namespace Oggio.Cli;

/// <summary>What og reads from the computer around it. Tests supply their own.</summary>
public sealed record CliEnvironment(Func<string, string?> Configuration);
