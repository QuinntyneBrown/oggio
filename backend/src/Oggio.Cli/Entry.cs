namespace Oggio.Cli;

// A named entry class keeps the tool's Program out of the way of the API's in the test project.
internal static class Entry
{
    private static int Main(string[] args)
    {
        using var cancel = new CancellationTokenSource();
        // The first Ctrl+C lets a transfer roll back and clean up. A second one ends the process.
        Console.CancelKeyPress += (_, pressed) =>
        {
            pressed.Cancel = !cancel.IsCancellationRequested;
            cancel.Cancel();
        };
        // .NET spells ConnectionStrings:Sql as ConnectionStrings__Sql in the environment.
        var environment = new CliEnvironment(name => Environment.GetEnvironmentVariable(name.Replace(":", "__")))
        {
            Cancel = cancel.Token
        };
        return CliHost.Run(args, Console.Out, Console.Error, environment);
    }
}
