namespace Oggio.Cli;

// A named entry class keeps the tool's Program out of the way of the API's in the test project.
internal static class Entry
{
    private static int Main(string[] args) =>
        CliHost.Run(args, Console.Out, Console.Error, new CliEnvironment(Environment.GetEnvironmentVariable));
}
