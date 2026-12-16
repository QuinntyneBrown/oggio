namespace Oggio.Cli;

// A named entry class keeps the tool's Program out of the way of the API's in the test project.
internal static class Entry
{
    private static int Main(string[] args) =>
        // .NET spells ConnectionStrings:Sql as ConnectionStrings__Sql in the environment.
        CliHost.Run(args, Console.Out, Console.Error,
            new CliEnvironment(name => Environment.GetEnvironmentVariable(name.Replace(":", "__"))));
}
